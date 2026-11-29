using AirlineReservation.Application.Common.Interfaces;
using AirlineReservation.Application.DTOs.Ai;

namespace AirlineReservation.Application.Common.Services;

/// <summary>
/// Intelligent natural language concierge service for SkyReserve airline customer support.
/// Analyzes user intent, provides bilingual (AZ/EN) responses, and suggests contextual actions.
/// </summary>
public class AiAssistantService : IAiAssistantService
{
    public Task<AiChatResponseDto> ProcessQueryAsync(string userMessage, string? language = "az", CancellationToken cancellationToken = default)
    {
        var text = (userMessage ?? string.Empty).Trim().ToLowerInvariant();
        bool isEnglish = string.Equals(language, "en", StringComparison.OrdinalIgnoreCase);

        // 1. Baggage / Luggage
        if (text.Contains("baqaj") || text.Contains("çanta") || text.Contains("canta") ||
            text.Contains("kilo") || text.Contains("yük") || text.Contains("yuk") ||
            text.Contains("baggage") || text.Contains("luggage") || text.Contains("kg") ||
            text.Contains("weight"))
        {
            return Task.FromResult(new AiChatResponseDto
            {
                Category = "Baggage",
                ActionUrl = "faq.html#baggage",
                ActionTitle = isEnglish ? "View Baggage Policies" : "Baqaj Qaydalarına Bax",
                Answer = isEnglish
                    ? "On SkyReserve flights, every passenger is entitled to 1 complimentary cabin bag up to 8 kg (55x40x23 cm). Standard checked baggage is 23 kg for Economy and 32 kg for Business class. Extra weight allowance can be pre-booked during checkout starting from 25 AZN."
                    : "SkyReserve reyslərində hər sərnişin üçün 1 ədəd 8 kq-lıq əl yükü (55x40x23 sm) pulsuzdur. Qeydiyyatdan keçən standart baqaj 23 kq (Ekonom sinif) və 32 kq (Biznes sinif) təşkil edir. Əlavə baqaj çəkisini bilet sifarişi zamanı 25 ₼-dən başlayan sərfəli qiymətlərlə əlavə edə bilərsiniz.",
                SuggestedQuestions = isEnglish
                    ? ["Can I carry a laptop bag?", "How much does extra baggage cost?", "What items are prohibited?"]
                    : ["Noutbuk çantasını salona apara bilərəm?", "Əlavə baqaj qiyməti nə qədərdir?", "Bileti necə ləğv edə bilərəm?"]
            });
        }

        // 2. Cancellation & Tiered Refund
        if (text.Contains("ləğv") || text.Contains("legv") || text.Contains("qaytar") ||
            text.Contains("refund") || text.Contains("cancel") || text.Contains("cərimə") ||
            text.Contains("cerime") || text.Contains("faiz") || text.Contains("penalty"))
        {
            return Task.FromResult(new AiChatResponseDto
            {
                Category = "Refund",
                ActionUrl = "my-trips.html",
                ActionTitle = isEnglish ? "Go to My Trips" : "Səfərlərim Səhifəsi",
                Answer = isEnglish
                    ? "SkyReserve applies an automatic, transparent tiered refund policy based on departure date:\n• More than 30 days before departure: 100% full refund (0% fee)\n• 20 to 30 days: 80% refund (20% fee)\n• 14 to 20 days: 60% refund (40% fee)\n• 7 to 14 days: 50% refund (50% fee)\n• 1 to 7 days: 40% refund (60% fee)\n• Under 24 hours: 20% refund\nYou can cancel your booking and preview exact refund amounts directly in 'My Trips'."
                    : "SkyReserve-də biletin ləğvi uçuşa qalan gün sayına görə şəffaf pilləli qayda ilə həyata keçirilir:\n• 30 gündən çox qaldıqda: 100% tam geri qaytarılma (0% rüsum)\n• 20–30 gün qaldıqda: 80% geri qaytarılma\n• 14–20 gün qaldıqda: 60% geri qaytarılma\n• 7–14 gün qaldıqda: 50% geri qaytarılma\n• 1–7 gün qaldıqda: 40% geri qaytarılma\n• 24 saatdan az qaldıqda: 20% geri qaytarılma\nBiletinizi 'Biletlərim' səhifəsindən dərhal ləğv edə bilərsiniz.",
                SuggestedQuestions = isEnglish
                    ? ["How long does the refund take?", "Can I change my flight date?", "What is the 10-minute hold?"]
                    : ["Pul karta nə vaxt qayıdır?", "Uçuşun tarixini dəyişmək olar?", "Baqaj qaydaları nələrdir?"]
            });
        }

        // 3. Live Flight Tracking
        if (text.Contains("izlə") || text.Contains("izle") || text.Contains("xəritə") ||
            text.Contains("xerite") || text.Contains("canlı") || text.Contains("canli") ||
            text.Contains("radar") || text.Contains("tracking") || text.Contains("live") ||
            text.Contains("map") || text.Contains("hardadır") || text.Contains("hardadir"))
        {
            return Task.FromResult(new AiChatResponseDto
            {
                Category = "Tracking",
                ActionUrl = "tracking.html",
                ActionTitle = isEnglish ? "Open Live Flight Map" : "Canlı Xəritəni Aç",
                Answer = isEnglish
                    ? "You can track active flights in real time on our interactive Leaflet radar map. We calculate spherical Great Circle arc trajectories, current coordinates, speed (860 km/h), cruise altitude (10,500 m), and heading angles with 5-second updates and voice announcements."
                    : "Sistemimizdə 'Canlı İzləmə' səhifəsi vasitəsilə havada olan təyyarələri interaktiv dünya xəritəsində canlı izləyə bilərsiniz. Təyyarənin cari mövqeyi, uçuş bucağı, hündürlüyü (10,500 m) və sürəti hər 5 saniyədən bir peyk koordinatları ilə yenilənir və səslə oxunur.",
                SuggestedQuestions = isEnglish
                    ? ["How fast do commercial planes fly?", "How to center the map on plane?", "How to download boarding pass?"]
                    : ["Təyyarə hansı hündürlükdə uçur?", "Xəritəni necə təyyarəyə fokuslayım?", "Biletlərimə necə baxım?"]
            });
        }

        // 4. Seat Hold & Concurrency Guarantee
        if (text.Contains("hold") || text.Contains("qorunma") || text.Contains("10 dəqiqə") ||
            text.Contains("10 deqiqe") || text.Contains("tutulma") || text.Contains("kilid") ||
            text.Contains("lock") || text.Contains("concurrency"))
        {
            return Task.FromResult(new AiChatResponseDto
            {
                Category = "Hold",
                ActionUrl = "faq.html#hold",
                ActionTitle = isEnglish ? "Read Hold Policy" : "10 Dəqiqəlik Hold Haqqında",
                Answer = isEnglish
                    ? "When you select a seat on the cabin map, it is immediately locked exclusively for your session for exactly 10 minutes. During this period, no other user can book or purchase that seat. If checkout is not completed within 10 minutes, the lock expires automatically."
                    : "Oturacaq xəritəsində yer seçdiyiniz anda həmin yer 10 dəqiqə müddətinə yalnız sizin üçün qorunur (Hold statusu). Bu 10 dəqiqə ərzində başqa heç bir istifadəçi o yeri ala bilməz. Vaxt bitdikdə yer avtomatik olaraq digər sərnişinlər üçün yenidən açılır.",
                SuggestedQuestions = isEnglish
                    ? ["Can two people book the same seat?", "What payment methods are supported?", "How to download boarding pass?"]
                    : ["İki nəfər eyni yeri ala bilərmi?", "Hansı kartlar qəbul olunur?", "Bileti necə ləğv edim?"]
            });
        }

        // 5. Boarding Pass & QR Code
        if (text.Contains("boarding") || text.Contains("pass") || text.Contains("qeydiyyat") ||
            text.Contains("check-in") || text.Contains("checkin") || text.Contains("çap") ||
            text.Contains("cap") || text.Contains("pdf") || text.Contains("qr"))
        {
            return Task.FromResult(new AiChatResponseDto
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
            });
        }

        // 6. Food & In-Flight Dining
        if (text.Contains("yemək") || text.Contains("yemek") || text.Contains("menyü") ||
            text.Contains("menyu") || text.Contains("vegetarian") || text.Contains("çay") ||
            text.Contains("meal") || text.Contains("food") || text.Contains("dining") ||
            text.Contains("breakfast"))
        {
            return Task.FromResult(new AiChatResponseDto
            {
                Category = "Meals",
                ActionUrl = "flights.html",
                ActionTitle = isEnglish ? "Search Flights" : "Uçuşlara Bax",
                Answer = isEnglish
                    ? "All international flights include complimentary premium coffee, tea, and refreshments. You can customize your dining preferences by choosing Gourmet Standard, Hot Breakfast, or Vegan/Vegetarian meal sets during booking."
                    : "Bütün beynəlxalq reyslərimizdə isti və soyuq içkilər pulsuzdur. Bilet sifarişi zamanı zövqünüzə uyğun olaraq Lüks Standart menyu, İsti Səhər yeməyi və ya Vegetarian/Vegan menyusu sifariş edə bilərsiniz.",
                SuggestedQuestions = isEnglish
                    ? ["Is special meal free of charge?", "What are the baggage allowances?", "How to track flight?"]
                    : ["Xüsusi yemək üçün əlavə ödəniş varmı?", "Baqaj qaydaları nələrdir?", "Uçuşu canlı necə izləyim?"]
            });
        }

        // 7. Routes & Destinations
        if (text.Contains("marşrut") || text.Contains("marsrut") || text.Contains("şəhər") ||
            text.Contains("seher") || text.Contains("ölkə") || text.Contains("olke") ||
            text.Contains("dubay") || text.Contains("dubai") || text.Contains("istanbul") ||
            text.Contains("london") || text.Contains("frankfurt") || text.Contains("new york") ||
            text.Contains("bakı") || text.Contains("baki") || text.Contains("reys"))
        {
            return Task.FromResult(new AiChatResponseDto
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
            });
        }

        // 8. General / Greeting
        return Task.FromResult(new AiChatResponseDto
        {
            Category = "General",
            ActionUrl = "flights.html",
            ActionTitle = isEnglish ? "Explore Flights" : "Uçuşları Kəşf Et",
            Answer = isEnglish
                ? "Hello! I am SkyAssistant, your personal AI travel concierge for SkyReserve. I can assist you with flight search, baggage limits, 10-minute seat hold, cancellation and refund tiers, or real-time flight tracking. How can I help you today?"
                : "Salam! Mən SkyReserve-in rəsmi süni intellekt köməkçisiyəm (SkyAssistant). Sizə uçuş axtarışı, baqaj çəkisi, oturacaqların 10 dəqiqəlik qorunması, biletin ləğvi və pulun qaytarılma qaydaları, yaxud canlı xəritədə təyyarə izləmə ilə bağlı kömək edə bilərəm. Sizə necə kömək edə bilərəm?",
            SuggestedQuestions = isEnglish
                ? ["What are the baggage allowances?", "How does cancellation refund work?", "How to track a flight live?"]
                : ["Baqaj qaydaları nələrdir?", "Bileti ləğv etsəm pul necə qayıdır?", "Uçuşu canlı necə izləyə bilərəm?"]
        });
    }
}
