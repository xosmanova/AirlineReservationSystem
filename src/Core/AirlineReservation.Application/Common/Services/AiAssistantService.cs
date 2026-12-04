using System.Globalization;
using System.Text;
using AirlineReservation.Application.Common.Constants;
using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.Contracts.Persistence;
using AirlineReservation.Application.DTOs.Ai;
using AirlineReservation.Domain.Entities;

namespace AirlineReservation.Application.Common.Services;

/// <summary>
/// Intelligent natural language concierge service for SkyReserve airline customer support.
/// Analyzes user intent using normalized bilingual (AZ/EN) keyword matching, queries live
/// flight inventory for cheapest upcoming fares, and suggests contextual actions.
/// </summary>
public class AiAssistantService : IAiAssistantService
{
    private static readonly KeywordRule ExplicitCheapestRule = new(
        ExactWords: ["cheap", "cheapest", "cheaper"],
        PrefixStems: ["ucuz"]);

    private static readonly KeywordRule PriceCheapestRule = new(
        ExactWords: ["price", "prices", "cost", "costs", "fare", "fares"],
        PrefixStems: ["qiymət", "qiyməti", "neçəyə", "neceye"]);

    private static readonly KeywordRule BaggageRule = new(
        ExactWords: ["baggage", "luggage", "kg", "kq", "weight", "weights"],
        PrefixStems: ["baqaj", "çanta", "canta", "kilo"]);

    private static readonly KeywordRule RefundRule = new(
        ExactWords: ["penalty", "penalties"],
        PrefixStems: ["ləğv", "legv", "qaytar", "cərimə", "cerime", "faiz", "refund", "cancel"]);

    private static readonly KeywordRule TrackingRule = new(
        ExactWords: ["canlı", "canli", "tracking", "track", "live", "map", "hardadır", "hardadir"],
        PrefixStems: ["izlə", "izle", "xəritə", "xerite", "radar"]);

    private static readonly KeywordRule HoldRule = new(
        ExactWords: ["hold", "holds", "lock", "locked", "locking", "concurrency"],
        PrefixStems: ["qorunma", "tutulma", "kilid"],
        Phrases: ["10 dəqiqə", "10 deqiqe"]);

    private static readonly KeywordRule BoardingPassRule = new(
        ExactWords: ["boarding", "pass", "checkin", "çap", "cap", "pdf", "qr"],
        PrefixStems: ["qeydiyyat"],
        Phrases: ["check-in", "check in"]);

    private static readonly KeywordRule MealsRule = new(
        ExactWords: ["vegetarian", "vegan", "çay", "meal", "meals", "food", "dining", "breakfast"],
        PrefixStems: ["yemək", "yemek", "yeməy", "menyü", "menyu"]);

    private static readonly KeywordRule DestinationsRule = new(
        ExactWords: ["baku"],
        PrefixStems: ["marşrut", "marsrut", "şəhər", "seher", "ölkə", "olke", "dubay", "dubai", "istanbul", "london", "frankfurt", "bakı", "baki", "reys"],
        Phrases: ["new york", "nyu york"]);

    private readonly IUnitOfWork _unitOfWork;
    private readonly IBusinessTime _businessTime;
    private readonly ICheapestFlightFinder _cheapestFlightFinder;
    private readonly TimeProvider _timeProvider;

    public AiAssistantService(
        IUnitOfWork unitOfWork,
        IBusinessTime businessTime,
        ICheapestFlightFinder cheapestFlightFinder,
        TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _businessTime = businessTime ?? throw new ArgumentNullException(nameof(businessTime));
        _cheapestFlightFinder = cheapestFlightFinder ?? throw new ArgumentNullException(nameof(cheapestFlightFinder));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<AiChatResponseDto> ProcessQueryAsync(
        string userMessage,
        string? language = "az",
        CancellationToken cancellationToken = default)
    {
        var normalizedText = NormalizeText(userMessage);
        var words = normalizedText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool isEnglish = string.Equals(language, "en", StringComparison.OrdinalIgnoreCase);

        // 0. Explicit cheapest-flight queries ("ucuz", "cheap", "cheapest") ALWAYS take priority
        if (MatchesRule(normalizedText, words, ExplicitCheapestRule))
        {
            return await BuildCheapestFlightResponseAsync(normalizedText, words, isEnglish, cancellationToken);
        }

        // 1. Baggage / Luggage (excluding download verbs like "yüklə" which belong to PDF/boarding pass)
        if (MatchesRule(normalizedText, words, BaggageRule) ||
            words.Any(w => w.StartsWith("yuk", StringComparison.Ordinal) && !w.StartsWith("yukle", StringComparison.Ordinal)))
        {
            return new AiChatResponseDto
            {
                Category = "Baggage",
                ActionUrl = "flights.html",
                ActionTitle = isEnglish ? "Search Flights" : "Uçuşları Axtar",
                // Same options and fees as checkout (AncillaryPricing is the single source)
                Answer = isEnglish
                    ? $"Every ticket includes standard checked baggage (20 kg). During checkout you can add extra baggage for each passenger: +20 kg for {FormatFee(AncillaryPricing.Heavy20BaggageFee)} AZN or +32 kg for {FormatFee(AncillaryPricing.Heavy32BaggageFee)} AZN."
                    : $"Hər biletə standart qeydiyyat baqajı (20 kq) daxildir. Bilet alarkən hər sərnişin üçün əlavə baqaj seçə bilərsiniz: +20 kq — {FormatFee(AncillaryPricing.Heavy20BaggageFee)} ₼, +32 kq — {FormatFee(AncillaryPricing.Heavy32BaggageFee)} ₼.",
                SuggestedQuestions = isEnglish
                    ? ["What meal options are there?", "How does cancellation refund work?", "How does the 10-minute seat hold work?"]
                    : ["Hansı yeməklər var?", "Bileti necə ləğv edə bilərəm?", "10 dəqiqəlik oturacaq kilidi necə işləyir?"]
            };
        }

        // 2. Cancellation & Tiered Refund
        if (MatchesRule(normalizedText, words, RefundRule))
        {
            return new AiChatResponseDto
            {
                Category = "Refund",
                ActionUrl = "my-trips.html",
                ActionTitle = isEnglish ? "Go to My Trips" : "Səfərlərim Səhifəsi",
                Answer = isEnglish
                    ? "SkyReserve applies an automatic, transparent tiered refund policy based on departure date:\n• More than 30 days before departure: 100% full refund (0% fee)\n• 20 to 30 days: 80% refund (20% fee)\n• 14 to 20 days: 60% refund (40% fee)\n• 7 to 14 days: 50% refund (50% fee)\n• 1 to 7 days: 40% refund (60% fee)\n• 24 hours or less: 20% refund (80% fee)\n• After departure: cancellation is not permitted (no refund)\nYou can cancel your booking and preview exact refund amounts directly in 'My Trips'."
                    : "SkyReserve-də biletin ləğvi uçuşa qalan vaxta görə şəffaf pilləli qayda ilə həyata keçirilir:\n• 30 gündən çox qaldıqda: 100% tam geri qaytarılma (0% rüsum)\n• 20–30 gün qaldıqda: 80% geri qaytarılma\n• 14–20 gün qaldıqda: 60% geri qaytarılma\n• 7–14 gün qaldıqda: 50% geri qaytarılma\n• 1–7 gün qaldıqda: 40% geri qaytarılma\n• 24 saat və ya az qaldıqda: 20% geri qaytarılma\n• Uçuş başladıqdan sonra: ləğv edilmir və ödəniş qaytarılmır\nBiletinizi 'Səfərlərim' səhifəsindən dərhal ləğv edə bilərsiniz.",
                SuggestedQuestions = isEnglish
                    ? ["How long does the refund take?", "Can I change my flight date?", "What is the 10-minute hold?"]
                    : ["Pul karta nə vaxt qayıdır?", "Uçuşun tarixini dəyişmək olar?", "Baqaj qaydaları nələrdir?"]
            };
        }

        // 3. Live Flight Tracking
        if (MatchesRule(normalizedText, words, TrackingRule))
        {
            return new AiChatResponseDto
            {
                Category = "Tracking",
                ActionUrl = "tracking.html",
                ActionTitle = isEnglish ? "Open Live Flight Map" : "Canlı Xəritəni Aç",
                Answer = isEnglish
                    ? "On the Live Tracking page you can see flights that are in the air on a map. The position is simulated, not real satellite or radar data: it is calculated from the flight's scheduled times along the great-circle route between the two airports. Altitude, speed and heading come from the same model and refresh every 5 seconds."
                    : "'Canlı İzləmə' səhifəsində havada olan reysləri xəritədə görə bilərsiniz. Mövqe simulyasiyadır, real peyk və ya radar məlumatı deyil: reysin cədvəl vaxtlarına görə iki aeroport arasındakı böyük dairə marşrutu üzrə hesablanır. Hündürlük, sürət və istiqamət də bu modeldən çıxır və hər 5 saniyədən bir yenilənir.",
                SuggestedQuestions = isEnglish
                    ? ["How fast do commercial planes fly?", "How to center the map on plane?", "How to download boarding pass?"]
                    : ["Təyyarə hansı hündürlükdə uçur?", "Xəritəni necə təyyarəyə fokuslayım?", "Biletlərimə necə baxım?"]
            };
        }

        // 4. Seat Hold & Concurrency Guarantee
        if (MatchesRule(normalizedText, words, HoldRule))
        {
            return new AiChatResponseDto
            {
                Category = "Hold",
                ActionUrl = "faq.html#hold",
                ActionTitle = isEnglish ? "Read Hold Policy" : "10 Dəqiqəlik Hold Haqqında",
                Answer = isEnglish
                    ? "After you select seats on the seat map and press \"Continue and Hold Seat\", those seats are held for you for 10 minutes. During this time no other user can hold or buy them. Just selecting a seat does not lock it. If payment is not completed within 10 minutes, the hold expires and the seats are released automatically."
                    : "Oturacaq xəritəsində yerləri seçib \"Davam et və Yeri Kilidlə\" düyməsini basdığınız andan həmin yerlər 10 dəqiqə yalnız sizin üçün saxlanılır. Bu müddətdə başqa istifadəçi onları tuta və ya ala bilməz. Sadəcə yer seçmək onu kilidləmir. 10 dəqiqə ərzində ödəniş tamamlanmasa, yerlər avtomatik azad olunur.",
                SuggestedQuestions = isEnglish
                    ? ["Can two people book the same seat?", "What payment methods are supported?", "How to download boarding pass?"]
                    : ["İki nəfər eyni yeri ala bilərmi?", "Hansı kartlar qəbul olunur?", "Bileti necə ləğv edim?"]
            };
        }

        // 5. Boarding Pass & QR Code
        if (MatchesRule(normalizedText, words, BoardingPassRule))
        {
            return new AiChatResponseDto
            {
                Category = "CheckIn",
                ActionUrl = "my-trips.html",
                ActionTitle = isEnglish ? "Download Boarding Pass" : "Boarding Pass Yüklə",
                Answer = isEnglish
                    ? "Confirmed bookings can download an official A5 PDF Boarding Pass from 'My Trips'. Each pass features flight timings, aircraft details, seat number, and an encrypted QR code for touchless airport gate verification."
                    : "Təsdiqlənmiş biletləriniz üçün 'Biletlərim' səhifəsindən dərhal rəsmi A5 formatlı PDF Boarding Pass endirə bilərsiniz. Hər biletin üzərində sürətli qeydiyyat üçün unikal QR kod və hava limanı təhlükəsizlik stub-ı mövcuddur.",
                SuggestedQuestions = isEnglish
                    ? ["Do I need to print the PDF?", "What is PNR code?", "Can I track my flight live?"]
                    : ["PDF bileti çap etmək məcburidirmi?", "PNR kodu nədir?", "Reysi canlı necə izləyim?"]
            };
        }

        // 6. Food & In-Flight Dining
        if (MatchesRule(normalizedText, words, MealsRule))
        {
            return new AiChatResponseDto
            {
                Category = "Meals",
                ActionUrl = "flights.html",
                ActionTitle = isEnglish ? "Search Flights" : "Uçuşlara Bax",
                Answer = isEnglish
                    ? $"During checkout you can choose a meal for each passenger: standard snack (free), hot breakfast ({FormatFee(AncillaryPricing.BreakfastMealFee)} AZN), vegetarian menu ({FormatFee(AncillaryPricing.VegetarianMealFee)} AZN) or halal menu ({FormatFee(AncillaryPricing.HalalMealFee)} AZN)."
                    : $"Bilet alarkən hər sərnişin üçün yemək seçə bilərsiniz: standart qəlyanaltı (pulsuz), isti səhər yeməyi ({FormatFee(AncillaryPricing.BreakfastMealFee)} ₼), vegetarian menyu ({FormatFee(AncillaryPricing.VegetarianMealFee)} ₼) və ya halal menyu ({FormatFee(AncillaryPricing.HalalMealFee)} ₼).",
                SuggestedQuestions = isEnglish
                    ? ["Is special meal free of charge?", "What are the baggage allowances?", "How to track flight?"]
                    : ["Xüsusi yemək üçün əlavə ödəniş varmı?", "Baqaj qaydaları nələrdir?", "Uçuşu canlı necə izləyim?"]
            };
        }

        // 6b. Generic price / fare queries not matched by policy topics (1–6) resolve to CheapestFlight
        if (MatchesRule(normalizedText, words, PriceCheapestRule))
        {
            return await BuildCheapestFlightResponseAsync(normalizedText, words, isEnglish, cancellationToken);
        }

        // 7. Routes & Destinations
        if (MatchesRule(normalizedText, words, DestinationsRule))
        {
            return new AiChatResponseDto
            {
                Category = "Destinations",
                ActionUrl = "flights.html",
                ActionTitle = isEnglish ? "Find Flights" : "Uçuşları Axtar",
                Answer = isEnglish
                    ? "SkyReserve connects Baku (GYD), Istanbul (IST/SAW), Dubai (DXB), London (LHR), Frankfurt (FRA), and New York (JFK). You can use speech search on the home page to find the best available flights in seconds."
                    : "SkyReserve hazırda Bakı (GYD), İstanbul (IST/SAW), Dubai (DXB), London (LHR), Frankfurt (FRA) və Nyu-York (JFK) şəhərlərinə müntəzəm uçuşlar həyata keçirir. Ana səhifədə mikrofon düyməsini sıxaraq səslə dərhal axtarış edə bilərsiniz.",
                SuggestedQuestions = isEnglish
                    ? ["How does voice search work?", "What are ticket prices to Istanbul?", "What is the baggage limit?"]
                    : ["Səslə axtarış necə işləyir?", "İstanbula bilet qiyməti nə qədərdir?", "Baqaj limiti nə qədərdir?"]
            };
        }

        // 8. Honest Fallback (unrecognized intent)
        return new AiChatResponseDto
        {
            Category = "General",
            ActionUrl = "flights.html",
            ActionTitle = isEnglish ? "Explore Flights" : "Uçuşları Kəşf Et",
            Answer = isEnglish
                ? "I did not fully understand your question. I can help you with these topics: cheapest flights, baggage rules, ticket cancellation and refunds, live tracking, 10-minute seat hold, boarding pass, meal options, and routes."
                : "Bu sualı tam anlamadım. Mən bu mövzularda kömək edə bilərəm: ən ucuz uçuşlar, baqaj qaydaları, biletin ləğvi və geri qaytarma, canlı izləmə, 10 dəqiqəlik oturacaq kilidi, boarding pass, yemək seçimləri, marşrutlar.",
            SuggestedQuestions = isEnglish
                ? ["What are the baggage allowances?", "How does cancellation refund work?", "How to track a flight live?"]
                : ["Baqaj qaydaları nələrdir?", "Bileti ləğv etsəm pul necə qayıdır?", "Uçuşu canlı necə izləyə bilərəm?"]
        };
    }

    private async Task<AiChatResponseDto> BuildCheapestFlightResponseAsync(
        string normalizedText,
        string[] words,
        bool isEnglish,
        CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var untilUtc = nowUtc.AddDays(CheapestFlightFinder.UpcomingSearchWindowDays);

        var (departureAirportIds, arrivalAirportIds) =
            await ExtractRouteAirportIdsAsync(normalizedText, words, cancellationToken);

        var (cheapestFlight, startingPrice) = await _cheapestFlightFinder.FindAsync(
            nowUtc,
            untilUtc,
            departureAirportIds,
            arrivalAirportIds,
            cancellationToken);

        if (cheapestFlight is null)
        {
            return new AiChatResponseDto
            {
                Category = "CheapestFlight",
                ActionUrl = "flights.html",
                ActionTitle = isEnglish ? "Explore Flights" : "Uçuşları Kəşf Et",
                Answer = isEnglish
                    ? "No flights with available seats were found in the next 30 days."
                    : "Yaxın 30 gündə boş yeri olan reys tapılmadı.",
                SuggestedQuestions = isEnglish
                    ? ["What are the baggage allowances?", "How does cancellation refund work?", "Which routes do you fly?"]
                    : ["Baqaj qaydaları nələrdir?", "Bileti ləğv etsəm pul necə qayıdır?", "Hansı şəhərlərə uçuşlar var?"]
            };
        }

        var depCity = cheapestFlight.DepartureAirport?.City ?? string.Empty;
        var depIata = cheapestFlight.DepartureAirport?.IataCode ?? string.Empty;
        var arrCity = cheapestFlight.ArrivalAirport?.City ?? string.Empty;
        var arrIata = cheapestFlight.ArrivalAirport?.IataCode ?? string.Empty;

        var departureBaku = _businessTime.ToLocal(cheapestFlight.DepartureTimeUtc);
        var formattedDate = departureBaku.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
        var formattedPrice = startingPrice.ToString("0.00", CultureInfo.InvariantCulture);

        return new AiChatResponseDto
        {
            Category = "CheapestFlight",
            ActionUrl = "flights.html",
            ActionTitle = isEnglish ? "Explore Flights" : "Uçuşları Kəşf Et",
            Answer = isEnglish
                ? $"Currently the cheapest flight is: {depCity} ({depIata}) → {arrCity} ({arrIata}), {formattedDate} (Baku time), flight {cheapestFlight.FlightNumber} — starting from {formattedPrice} AZN. Price may vary depending on your selected seat."
                : $"Hazırda ən ucuz reys: {depCity} ({depIata}) → {arrCity} ({arrIata}), {formattedDate}, reys {cheapestFlight.FlightNumber} — {formattedPrice} ₼-dan başlayaraq. Qiymət seçdiyiniz oturacağa görə dəyişə bilər.",
            SuggestedQuestions = isEnglish
                ? ["What are the baggage allowances?", "How does cancellation refund work?", "How does the 10-minute seat hold work?"]
                : ["Baqaj qaydaları nələrdir?", "Bileti ləğv etsəm pul necə qayıdır?", "10 dəqiqəlik oturacaq kilidi necə işləyir?"]
        };
    }

    private static string FormatFee(decimal fee) => fee.ToString("0.##", CultureInfo.InvariantCulture);

    private async Task<(IReadOnlyCollection<int>? DepartureIds, IReadOnlyCollection<int>? ArrivalIds)> ExtractRouteAirportIdsAsync(
        string normalizedText,
        string[] words,
        CancellationToken cancellationToken)
    {
        var airports = await _unitOfWork.Airports.GetAllAsync(cancellationToken);
        if (airports.Count == 0)
        {
            return (null, null);
        }

        var cityGroups = new Dictionary<string, MatchedCityGroup>(StringComparer.Ordinal);

        foreach (var airport in airports)
        {
            var match = FindAirportMatch(airport, normalizedText, words);
            if (match is null)
            {
                continue;
            }

            var cityKey = NormalizeText(airport.City);
            if (string.IsNullOrEmpty(cityKey))
            {
                cityKey = $"airport-{airport.Id}";
            }

            if (!cityGroups.TryGetValue(cityKey, out var group))
            {
                group = new MatchedCityGroup(match.Value.Index, match.Value.Direction);
                cityGroups[cityKey] = group;
            }
            else
            {
                if (match.Value.Index < group.EarliestIndex)
                {
                    group.EarliestIndex = match.Value.Index;
                }

                if (group.Direction == RouteDirection.Unknown && match.Value.Direction != RouteDirection.Unknown)
                {
                    group.Direction = match.Value.Direction;
                }
            }

            group.AirportIds.Add(airport.Id);
        }

        if (cityGroups.Count == 0)
        {
            return (null, null);
        }

        var ordered = cityGroups.Values.OrderBy(g => g.EarliestIndex).ToList();

        if (ordered.Count >= 2)
        {
            var first = ordered[0];
            var second = ordered[1];

            if (first.Direction == RouteDirection.Arrival || second.Direction == RouteDirection.Departure)
            {
                return (second.AirportIds, first.AirportIds);
            }

            return (first.AirportIds, second.AirportIds);
        }

        var single = ordered[0];
        return single.Direction == RouteDirection.Departure
            ? (single.AirportIds, null)
            : (null, single.AirportIds);
    }

    private static (int Index, RouteDirection Direction)? FindAirportMatch(
        Airport airport,
        string normalizedText,
        string[] words)
    {
        int bestIndex = int.MaxValue;
        var bestDirection = RouteDirection.Unknown;

        var iata = NormalizeText(airport.IataCode);
        if (iata.Length == 3)
        {
            for (int i = 0; i < words.Length; i++)
            {
                if (string.Equals(words[i], iata, StringComparison.Ordinal))
                {
                    int idx = FindWordCharIndex(normalizedText, iata);
                    var dir = DetectDirectionFromContext(words, i, string.Empty);
                    if (idx >= 0 && idx < bestIndex)
                    {
                        bestIndex = idx;
                        bestDirection = dir;
                    }
                }
            }
        }

        foreach (var term in GetNormalizedCityTerms(airport))
        {
            if (term.Contains(' '))
            {
                int idx = FindPhraseStartIndex(normalizedText, term);
                if (idx >= 0 && idx < bestIndex)
                {
                    bestIndex = idx;
                    bestDirection = DetectPhraseDirection(normalizedText, idx, term.Length);
                }
            }
            else if (term.Length >= 4)
            {
                for (int i = 0; i < words.Length; i++)
                {
                    var word = words[i];
                    if (word.StartsWith(term, StringComparison.Ordinal))
                    {
                        int idx = FindWordCharIndex(normalizedText, word);
                        string suffix = word[term.Length..];
                        var dir = DetectDirectionFromContext(words, i, suffix);
                        if (idx >= 0 && idx < bestIndex)
                        {
                            bestIndex = idx;
                            bestDirection = dir;
                        }
                    }
                }
            }
        }

        return bestIndex == int.MaxValue ? null : (bestIndex, bestDirection);
    }

    private static IEnumerable<string> GetNormalizedCityTerms(Airport airport)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);

        var city = NormalizeText(airport.City);
        if (seen.Add(city) && !string.IsNullOrEmpty(city))
        {
            yield return city;
        }

        if (!string.IsNullOrWhiteSpace(airport.Aliases))
        {
            foreach (var rawAlias in airport.Aliases.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var alias = NormalizeText(rawAlias);
                if (!string.IsNullOrEmpty(alias) && seen.Add(alias))
                {
                    yield return alias;
                }
            }
        }
    }

    private static RouteDirection DetectDirectionFromContext(string[] words, int wordIndex, string suffix)
    {
        if (suffix is "dan" or "den")
        {
            return RouteDirection.Departure;
        }

        if (suffix is "a" or "e" or "ya" or "ye")
        {
            return RouteDirection.Arrival;
        }

        if (wordIndex > 0)
        {
            var prev = words[wordIndex - 1];
            if (prev is "from")
            {
                return RouteDirection.Departure;
            }

            if (prev is "to")
            {
                return RouteDirection.Arrival;
            }
        }

        return RouteDirection.Unknown;
    }

    private static RouteDirection DetectPhraseDirection(string normalizedText, int startIndex, int phraseLength)
    {
        int afterIdx = startIndex + phraseLength;
        string suffix = string.Empty;
        while (afterIdx < normalizedText.Length && normalizedText[afterIdx] != ' ')
        {
            suffix += normalizedText[afterIdx++];
        }

        if (suffix is "dan" or "den")
        {
            return RouteDirection.Departure;
        }

        if (suffix is "a" or "e" or "ya" or "ye")
        {
            return RouteDirection.Arrival;
        }

        string before = normalizedText[..startIndex].TrimEnd();
        if (before.EndsWith("from", StringComparison.Ordinal))
        {
            return RouteDirection.Departure;
        }

        if (before.EndsWith("to", StringComparison.Ordinal))
        {
            return RouteDirection.Arrival;
        }

        return RouteDirection.Unknown;
    }

    private static int FindWordCharIndex(string normalizedText, string word)
    {
        int index = 0;
        while (index <= normalizedText.Length - word.Length)
        {
            int found = normalizedText.IndexOf(word, index, StringComparison.Ordinal);
            if (found < 0)
            {
                return -1;
            }

            bool startBoundary = found == 0 || normalizedText[found - 1] == ' ';
            int endPos = found + word.Length;
            bool endBoundary = endPos == normalizedText.Length || normalizedText[endPos] == ' ';
            if (startBoundary && endBoundary)
            {
                return found;
            }

            index = found + 1;
        }

        return -1;
    }

    private static bool MatchesRule(string normalizedText, string[] words, KeywordRule rule)
    {
        if (words.Length == 0)
        {
            return false;
        }

        foreach (var word in words)
        {
            if (rule.ExactWords.Contains(word))
            {
                return true;
            }

            foreach (var stem in rule.PrefixStems)
            {
                if (word.StartsWith(stem, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        foreach (var phrase in rule.Phrases)
        {
            if (FindPhraseStartIndex(normalizedText, phrase) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    private static int FindPhraseStartIndex(string normalizedText, string normalizedPhrase)
    {
        int index = 0;
        while (index <= normalizedText.Length - normalizedPhrase.Length)
        {
            int found = normalizedText.IndexOf(normalizedPhrase, index, StringComparison.Ordinal);
            if (found < 0)
            {
                return -1;
            }

            if (found == 0 || normalizedText[found - 1] == ' ')
            {
                return found;
            }

            index = found + 1;
        }

        return -1;
    }

    /// <summary>
    /// Normalizes text to lowercase ASCII-transliterated words (Azerbaijani chars mapped to Latin)
    /// with punctuation stripped and whitespace collapsed to single spaces.
    /// </summary>
    internal static string NormalizeText(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(input.Length);
        bool previousWasSpace = true;

        foreach (char rawChar in input)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(rawChar) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            char mapped = rawChar switch
            {
                'Ə' or 'ə' => 'e',
                'İ' or 'I' or 'ı' => 'i',
                'Ö' or 'ö' => 'o',
                'Ü' or 'ü' => 'u',
                'Ş' or 'ş' => 's',
                'Ç' or 'ç' => 'c',
                'Ğ' or 'ğ' => 'g',
                _ => char.ToLowerInvariant(rawChar)
            };

            if (char.IsLetterOrDigit(mapped))
            {
                sb.Append(mapped);
                previousWasSpace = false;
            }
            else if (!previousWasSpace)
            {
                sb.Append(' ');
                previousWasSpace = true;
            }
        }

        if (sb.Length > 0 && sb[^1] == ' ')
        {
            sb.Length--;
        }

        return sb.ToString();
    }

    private sealed class KeywordRule
    {
        public HashSet<string> ExactWords { get; }
        public string[] PrefixStems { get; }
        public string[] Phrases { get; }

        public KeywordRule(
            IEnumerable<string>? ExactWords = null,
            IEnumerable<string>? PrefixStems = null,
            IEnumerable<string>? Phrases = null)
        {
            this.ExactWords = (ExactWords ?? [])
                .Select(NormalizeText)
                .Where(s => !string.IsNullOrEmpty(s))
                .ToHashSet(StringComparer.Ordinal);

            this.PrefixStems = (PrefixStems ?? [])
                .Select(NormalizeText)
                .Where(s => !string.IsNullOrEmpty(s))
                .ToArray();

            this.Phrases = (Phrases ?? [])
                .Select(NormalizeText)
                .Where(s => !string.IsNullOrEmpty(s))
                .ToArray();
        }
    }

    private enum RouteDirection
    {
        Unknown = 0,
        Departure = 1,
        Arrival = 2
    }

    private sealed class MatchedCityGroup(int earliestIndex, RouteDirection direction)
    {
        public int EarliestIndex { get; set; } = earliestIndex;
        public RouteDirection Direction { get; set; } = direction;
        public List<int> AirportIds { get; } = [];
    }
}
