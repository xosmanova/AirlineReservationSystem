namespace AirlineReservation.Application.Common.Exceptions;

/// <summary>
/// Base for the application's HTTP-mapped exceptions. <see cref="Code"/> is an optional
/// machine-readable code (see <c>ApiCodes</c>) returned to the client; when it is not set,
/// the API returns a generic code for the status (NOT_FOUND, CONFLICT...).
/// </summary>
/// <example><c>throw new ConflictException("...") { Code = ApiCodes.SeatTaken };</c></example>
public abstract class AppException : Exception
{
    protected AppException(string message) : base(message)
    {
    }

    protected AppException(string message, Exception? innerException) : base(message, innerException)
    {
    }

    public string? Code { get; init; }

    /// <summary>
    /// Log-safe text for when <see cref="Exception.Message"/> carries personal data meant for the user
    /// (e.g. a passenger name). When null, the API logs the message with e-mails, phones and
    /// document numbers masked.
    /// </summary>
    public string? LogMessage { get; init; }
}
