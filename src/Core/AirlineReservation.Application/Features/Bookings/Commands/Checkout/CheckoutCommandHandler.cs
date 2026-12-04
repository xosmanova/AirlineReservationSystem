using System.Globalization;
using AirlineReservation.Application.Common.Constants;
using AirlineReservation.Application.Common.Exceptions;
using AirlineReservation.Application.Common.Helpers;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Common.Models;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Booking;
using AirlineReservation.Domain.Entities;
using AirlineReservation.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace AirlineReservation.Application.Features.Bookings.Commands.Checkout;

/// <summary>
/// CQRS handler executing the end-to-end checkout pipeline within an ACID database transaction.
/// Enforces atomic seat hold claim before payment charging, active ticket checks, server-side pricing verification,
/// pre-payment PNR selection, and payment reversal compensation upon any subsequent persistence failure.
/// </summary>
public class CheckoutCommandHandler : IRequestHandler<CheckoutCommand, ApiResponse<CheckoutResultDto>>
{
    /// <summary>Black Friday promo code accepted at checkout.</summary>
    public const string BlackFridayPromoCode = "BLACKFRIDAY";

    /// <summary>Black Friday discount rate (10%), applied per passenger after baggage and meal fees.</summary>
    public const decimal BlackFridayDiscountPercentage = 0.10m;

    /// <summary>Safety buffer applied on both sides of a flight interval for check-in and transfer overlap checks.</summary>
    public static readonly TimeSpan FlightOverlapBuffer = TimeSpan.FromHours(2);

    private readonly IUnitOfWork _unitOfWork;
    private readonly IPricingService _pricingService;
    private readonly IPnrGenerator _pnrGenerator;
    private readonly IPaymentGateway _paymentGateway;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CheckoutCommandHandler>? _logger;

    public CheckoutCommandHandler(
        IUnitOfWork unitOfWork,
        IPricingService pricingService,
        IPnrGenerator pnrGenerator,
        IPaymentGateway paymentGateway,
        TimeProvider timeProvider,
        ILogger<CheckoutCommandHandler>? logger = null)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _pricingService = pricingService ?? throw new ArgumentNullException(nameof(pricingService));
        _pnrGenerator = pnrGenerator ?? throw new ArgumentNullException(nameof(pnrGenerator));
        _paymentGateway = paymentGateway ?? throw new ArgumentNullException(nameof(paymentGateway));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _logger = logger;
    }

    public async Task<ApiResponse<CheckoutResultDto>> Handle(
        CheckoutCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Step 1: Read-only validation (flight exists and is sellable 404/409, seats belong to aircraft 404/400)
        var seatMapData = await _unitOfWork.Flights.GetFlightSeatMapDataAsync(request.FlightId, cancellationToken);
        if (seatMapData == null)
        {
            throw new NotFoundException(nameof(Flight), request.FlightId);
        }

        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        var departureUtc = DateTime.SpecifyKind(seatMapData.DepartureTimeUtc, DateTimeKind.Utc);
        bool isSellable = seatMapData.Status is FlightStatus.Scheduled or FlightStatus.Delayed
                          && departureUtc > utcNow;

        if (!isSellable)
        {
            throw new ConflictException(
                $"Flight {seatMapData.FlightNumber} is not sellable (status: {seatMapData.Status}).") { Code = ApiCodes.FlightNotSellable };
        }

        var aircraftSeatsById = seatMapData.Seats.ToDictionary(s => s.Id);
        var requestedSeatIds = request.Passengers.Select(p => p.SeatId).Distinct().ToList();

        var missingFromAircraft = requestedSeatIds
            .Where(id => !aircraftSeatsById.ContainsKey(id))
            .ToList();

        if (missingFromAircraft.Count > 0)
        {
            var seatsOnOtherAircraft = await _unitOfWork.Seats.FindAsync(
                s => missingFromAircraft.Contains(s.Id),
                cancellationToken);

            var foundElsewhereIds = seatsOnOtherAircraft.Select(s => s.Id).ToHashSet();
            var unknownSeatIds = missingFromAircraft
                .Where(id => !foundElsewhereIds.Contains(id))
                .ToList();

            if (unknownSeatIds.Count > 0)
            {
                throw new NotFoundException($"Seat(s) not found: {string.Join(", ", unknownSeatIds)}.");
            }

            var mismatchedLabels = seatsOnOtherAircraft.Select(s => $"{s.SeatNumber} (Id: {s.Id})");
            throw new BadRequestException(
                $"Seat(s) {string.Join(", ", mismatchedLabels)} do not belong to flight {seatMapData.FlightNumber}'s aircraft.") { Code = ApiCodes.SeatNotOnFlight };
        }

        // Validate none of the requested seats are already marked occupied in seat map data
        var occupiedInMap = requestedSeatIds
            .Where(id => seatMapData.OccupiedSeatIds.Contains(id))
            .Select(id => aircraftSeatsById[id].SeatNumber)
            .ToList();

        if (occupiedInMap.Count > 0)
        {
            throw new ConflictException(
                $"The following seat(s) are already occupied: {string.Join(", ", occupiedInMap)}.") { Code = ApiCodes.SeatTaken };
        }

        var blockedInMap = requestedSeatIds
            .Where(id => seatMapData.BlockedSeatIds.Contains(id))
            .Select(id => aircraftSeatsById[id].SeatNumber)
            .ToList();

        if (blockedInMap.Count > 0)
        {
            throw new ConflictException(
                $"The following seat(s) are blocked: {string.Join(", ", blockedInMap)}.") { Code = ApiCodes.SeatBlocked };
        }

        // Step 2: Begin ACID database transaction
        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            // Step 3: Load ALL of the user's holds for the flight (expired included).
            var userHolds = await _unitOfWork.SeatHolds.GetUserAllHoldsForFlightAsync(
                request.FlightId,
                request.UserId,
                cancellationToken);

            var requestedSeatSet = requestedSeatIds.ToHashSet();
            var heldSeatSet = userHolds.Select(h => h.SeatId).ToHashSet();

            // Passenger seat IDs must EQUAL held seat IDs, otherwise 409
            if (!requestedSeatSet.SetEquals(heldSeatSet))
            {
                var unheld = requestedSeatIds.Where(id => !heldSeatSet.Contains(id))
                    .Select(id => aircraftSeatsById[id].SeatNumber).ToList();
                var extraHeld = heldSeatSet.Where(id => !requestedSeatSet.Contains(id))
                    .Select(id => aircraftSeatsById.TryGetValue(id, out var s) ? s.SeatNumber : id.ToString()).ToList();

                string message = (unheld.Count > 0, extraHeld.Count > 0) switch
                {
                    (true, false) => $"Active seat hold required for checkout. You do not hold a reservation for seat(s): {string.Join(", ", unheld)}.",
                    (false, true) => $"Passenger seats do not match your holds. You also have reserved seat(s): {string.Join(", ", extraHeld)}.",
                    _ => "Passenger seats must match your held seats exactly."
                };

                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw new ConflictException(message) { Code = ApiCodes.HoldMismatch };
            }

            // Expired holds get their own clear message
            var expiredHolds = userHolds.Where(h => h.ExpiresAtUtc <= utcNow).ToList();
            if (expiredHolds.Count > 0)
            {
                var expiredSeatNumbers = expiredHolds.Select(h => aircraftSeatsById.TryGetValue(h.SeatId, out var s) ? s.SeatNumber : h.SeatId.ToString());
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw new ConflictException(
                    $"Your hold on seat(s) {string.Join(", ", expiredSeatNumbers)} has expired. Please reselect your seats.") { Code = ApiCodes.HoldExpired };
            }

            // Step 4: CLAIM: ExecuteDeleteAsync by hold Id. Deleted count must equal the hold count, otherwise 409 and NO charge.
            var holdIds = userHolds.Select(h => h.Id).ToList();
            var deletedCount = await _unitOfWork.SeatHolds.ClaimHoldsAsync(
                request.FlightId,
                request.UserId,
                holdIds,
                cancellationToken);

            if (deletedCount != holdIds.Count)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw new ConflictException("One or more seat holds could not be claimed or were already processed.") { Code = ApiCodes.HoldExpired };
            }

            // Step 5: Active-ticket check for these seats with TicketSpecifications.IsActive (inside the transaction)
            var occupiedSeatIds = await _unitOfWork.Seats.GetActiveOccupiedSeatIdsForFlightAsync(
                request.FlightId,
                requestedSeatIds,
                cancellationToken);

            if (occupiedSeatIds.Count > 0)
            {
                var occupiedSeatNumbers = occupiedSeatIds
                    .Select(id => aircraftSeatsById.TryGetValue(id, out var s) ? s.SeatNumber : id.ToString())
                    .ToList();

                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw new ConflictException(
                    $"The following seat(s) are already occupied: {string.Join(", ", occupiedSeatNumbers)}.") { Code = ApiCodes.SeatTaken };
            }

            // Step 6: Price from PricingService with optional baggage and meal ancillaries, plus seasonal promo discount.
            // If ExpectedTotalAmount is present and differs -> 409 PriceChanged
            var seatPrices = new Dictionary<int, decimal>();
            decimal totalAmount = 0m;

            decimal discountPercentage = 0m;
            if (!string.IsNullOrWhiteSpace(request.PromoCode))
            {
                var normalizedCode = request.PromoCode.Trim().ToUpperInvariant();
                if (normalizedCode != BlackFridayPromoCode)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    throw new BadRequestException($"Promo code '{request.PromoCode.Trim()}' is not valid.") { Code = ApiCodes.PromoInvalid };
                }

                discountPercentage = BlackFridayDiscountPercentage;
            }

            foreach (var passenger in request.Passengers)
            {
                var seat = aircraftSeatsById[passenger.SeatId];
                var breakdown = _pricingService.CalculateSeatPrice(new SeatPricingInput(
                    seatMapData.BasePrice,
                    seat.BasePriceMultiplier,
                    seat.IsWindow,
                    seat.IsAisle,
                    seatMapData.DepartureTimeUtc));

                decimal ancillaryFee = AncillaryPricing.CalculateAncillaryFee(passenger.BaggageOption, passenger.MealOption);
                decimal seatFinal = breakdown.FinalPrice + ancillaryFee;
                if (discountPercentage > 0m)
                {
                    seatFinal = Math.Round(seatFinal * (1m - discountPercentage), 2, MidpointRounding.AwayFromZero);
                }

                seatPrices[seat.Id] = seatFinal;
                totalAmount += seatFinal;
            }

            if (request.ExpectedTotalAmount.HasValue && request.ExpectedTotalAmount.Value != totalAmount)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw new ConflictException(
                    $"PriceChanged: The flight price has changed from {request.ExpectedTotalAmount.Value:F2} AZN to {totalAmount:F2} AZN. Please review the updated price before proceeding.") { Code = ApiCodes.PriceChanged };
            }

            // Step 6b: Passport active-ticket conflict check (same flight OR overlapping schedule with 2h buffer)
            // Executed inside the ACID transaction BEFORE payment gateway call; rollback preserves holds.
            var arrivalUtc = seatMapData.ArrivalTimeUtc.HasValue
                ? DateTime.SpecifyKind(seatMapData.ArrivalTimeUtc.Value, DateTimeKind.Utc)
                : departureUtc;
            var windowStartUtc = departureUtc - FlightOverlapBuffer;
            var windowEndUtc = arrivalUtc + FlightOverlapBuffer;

            var normalizedPassports = request.Passengers
                .Select(p => PassportNumberHelper.Normalize(p.PassportNumber))
                .Where(p => !string.IsNullOrEmpty(p))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            var passportConflict = await _unitOfWork.Bookings.FindConflictingActiveTicketAsync(
                request.FlightId,
                normalizedPassports,
                windowStartUtc,
                windowEndUtc,
                cancellationToken);

            if (passportConflict != null)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);

                var normalizedConflictPassport = PassportNumberHelper.Normalize(passportConflict.NormalizedPassportNumber);
                var conflictingPassenger = request.Passengers.FirstOrDefault(p =>
                    PassportNumberHelper.Normalize(p.PassportNumber) == normalizedConflictPassport);
                var passengerFullName = conflictingPassenger != null
                    ? $"{conflictingPassenger.FirstName.Trim()} {conflictingPassenger.LastName.Trim()}".Trim()
                    : "Sərnişin";

                var (bakuDeparture, _) = TimeZoneHelper.ConvertUtcToAirportLocal(
                    passportConflict.DepartureTimeUtc,
                    "Asia/Baku");
                var dateText = bakuDeparture.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);

                throw new ConflictException(
                    $"{passengerFullName} üçün göstərilən şəxsiyyət vəsiqəsi ilə bu vaxt aralığında artıq aktiv bilet var ({passportConflict.FlightNumber}, {dateText}).")
                {
                    Code = ApiCodes.PassportConflict,
                    // The message names the passenger for the user; the log gets the facts without the name
                    LogMessage = conflictingPassenger != null
                        ? $"Passenger {request.Passengers.IndexOf(conflictingPassenger) + 1}: document already has an active ticket in this time window ({passportConflict.FlightNumber}, {dateText})."
                        : $"A passenger document already has an active ticket in this time window ({passportConflict.FlightNumber}, {dateText})."
                };
            }

            // Step 7: Choose the PNR (AnyAsync, at most 5 attempts) BEFORE payment
            string pnrCode = string.Empty;
            for (int attempt = 0; attempt < 5; attempt++)
            {
                var candidate = _pnrGenerator.Generate();
                if (!await _unitOfWork.Bookings.PnrExistsAsync(candidate, cancellationToken))
                {
                    pnrCode = candidate;
                    break;
                }
            }

            if (string.IsNullOrEmpty(pnrCode))
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw new ConflictException("Failed to generate a unique PNR code after multiple attempts. Please retry.");
            }

            // Step 8: ProcessPaymentAsync.
            // Create an order reference before invoking the payment gateway.
            // If communication fails or times out, the outcome is UNKNOWN (issuer might have charged).
            // We roll back, attempt best-effort ReverseAsync(orderReference), and throw BadGatewayException (HTTP 502).
            var orderReference = $"ORD-{Guid.NewGuid():N}"[..18].ToUpperInvariant();

            var paymentRequest = new PaymentProcessRequest(
                totalAmount,
                "AZN",
                request.Card.CardNumber,
                request.Card.ExpiryMonthYear,
                request.Card.Cvv,
                request.Card.CardHolderName,
                orderReference);

            PaymentProcessResult paymentResult;
            try
            {
                paymentResult = await _paymentGateway.ProcessPaymentAsync(paymentRequest, cancellationToken);
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);

                try
                {
                    await _paymentGateway.ReverseAsync(
                        new PaymentReversalRequest(orderReference, totalAmount, "AZN"),
                        CancellationToken.None);
                }
                catch (Exception revEx)
                {
                    _logger?.LogError(revEx, "Best-effort reversal failed for order reference {OrderReference} after gateway communication error.", orderReference);
                }

                throw new BadGatewayException(
                    "Payment status unknown due to gateway communication failure. If your account was debited, a reversal has been requested. Please verify with your bank before retrying.",
                    ex) { Code = ApiCodes.PaymentStatusUnknown };
            }

            if (!paymentResult.Success)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw new BadRequestException(
                    $"Payment processing failed: {paymentResult.ErrorMessage ?? "Payment was declined by issuer."}") { Code = ApiCodes.PaymentDeclined };
            }

            // Step 9 & 10: After step 8 succeeded, ANY failure (write, commit, deadlock, unique constraint)
            // must rollback and call ReverseAsync (compensation) with CancellationToken.None!
            var transactionReference = paymentResult.TransactionReference ?? orderReference;
            try
            {
                var booking = new Booking
                {
                    PnrCode = pnrCode,
                    UserId = request.UserId,
                    TotalAmount = totalAmount,
                    Status = BookingStatus.Confirmed,
                    ContactEmail = request.Contact.Email.Trim(),
                    ContactPhone = request.Contact.PhoneNumber.Trim(),
                    ExpiresAtUtc = null
                };

                var payment = new Payment
                {
                    Booking = booking,
                    Amount = totalAmount,
                    PaymentDate = utcNow,
                    PaymentMethod = "CreditCard",
                    TransactionReference = transactionReference,
                    Status = PaymentStatus.Success
                };
                booking.Payment = payment;

                for (int i = 0; i < request.Passengers.Count; i++)
                {
                    var p = request.Passengers[i];
                    var seat = aircraftSeatsById[p.SeatId];
                    var passenger = new Passenger
                    {
                        FirstName = p.FirstName.Trim(),
                        LastName = p.LastName.Trim(),
                        PassportNumber = PassportNumberHelper.Normalize(p.PassportNumber),
                        DateOfBirth = p.DateOfBirth.Date,
                        Gender = !string.IsNullOrWhiteSpace(p.Gender) ? p.Gender.Trim() : "Other"
                    };

                    var ticket = new Ticket
                    {
                        Booking = booking,
                        TicketNumber = $"{pnrCode}-{i + 1}",
                        FlightId = request.FlightId,
                        SeatId = seat.Id,
                        Passenger = passenger,
                        Price = seatPrices[seat.Id],
                        // Canonical form ("heavy20" -> "Heavy20"); the validator has already rejected unknown options
                        BaggageOption = AncillaryPricing.NormalizeBaggageOption(p.BaggageOption) ?? AncillaryPricing.StandardOption,
                        MealOption = AncillaryPricing.NormalizeMealOption(p.MealOption) ?? AncillaryPricing.StandardOption,
                        IsCancelled = false
                    };

                    booking.Tickets.Add(ticket);
                }

                await _unitOfWork.Bookings.AddAsync(booking, CancellationToken.None);

                // Step 10: Commit transaction
                await _unitOfWork.CommitTransactionAsync(CancellationToken.None);

                var resultDto = new CheckoutResultDto
                {
                    BookingId = booking.Id,
                    PnrCode = booking.PnrCode,
                    TotalAmount = booking.TotalAmount,
                    Status = booking.Status.ToString(),
                    CreatedAtUtc = utcNow
                };

                return ApiResponse<CheckoutResultDto>.SuccessResult(resultDto, "Booking successfully completed.", 201);
            }
            catch (Exception postPaymentEx)
            {
                // Best effort rollback
                try
                {
                    await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
                }
                catch
                {
                    // Ignored if already rolled back by CommitTransactionAsync
                }

                // Compensation: Reverse payment with CancellationToken.None
                if (!string.IsNullOrWhiteSpace(transactionReference))
                {
                    try
                    {
                        await _paymentGateway.ReverseAsync(
                            new PaymentReversalRequest(transactionReference, totalAmount, "AZN"),
                            CancellationToken.None);
                    }
                    catch (Exception revEx)
                    {
                        _logger?.LogError(revEx, "Failed to reverse transaction {TransactionReference} during compensation.", transactionReference);
                    }
                }

                if (postPaymentEx is UniqueConstraintViolationException uex)
                {
                    if (string.Equals(uex.IndexName, DatabaseIndexNames.BookingPnrUnique, StringComparison.OrdinalIgnoreCase)
                        || (uex.IndexName != null && uex.IndexName.Contains("Pnr", StringComparison.OrdinalIgnoreCase)))
                    {
                        throw new ConflictException("A PNR collision occurred during booking creation. Your payment has been refunded. Please retry checkout.", uex);
                    }

                    if (string.Equals(uex.IndexName, DatabaseIndexNames.TicketFlightSeatUnique, StringComparison.OrdinalIgnoreCase)
                        || (uex.IndexName != null && uex.IndexName.Contains("Seat", StringComparison.OrdinalIgnoreCase)))
                    {
                        throw new ConflictException("One or more selected seats were just booked by another transaction. Your payment has been refunded.", uex) { Code = ApiCodes.SeatTaken };
                    }

                    throw new ConflictException("A database conflict occurred while finalizing your booking. Your payment has been refunded. Please retry.", uex);
                }

                throw;
            }
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            try
            {
                await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
            }
            catch
            {
                // Ignored if transaction already rolled back or committed
            }

            throw;
        }
        catch (Exception)
        {
            try
            {
                await _unitOfWork.RollbackTransactionAsync(CancellationToken.None);
            }
            catch
            {
                // Ignored if transaction already rolled back
            }

            throw;
        }
    }
}
