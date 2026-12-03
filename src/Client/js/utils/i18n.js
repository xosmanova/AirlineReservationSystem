/**
 * SkyReserve - Client Internationalization (i18n) Module
 * Provides full bilingual (Azerbaijani & English) localization across the platform.
 * Conforms to taste-skill and web-conventions standards.
 * Pure Vanilla ES6+ - Zero external dependencies.
 */

import { speechRecognition } from './speechRecognition.js';

export const SUPPORTED_LANGUAGES = ['az', 'en'];
const DEFAULT_LANGUAGE = 'az';
const STORAGE_KEY = 'skyreserve_lang';

export const translations = {
  az: {
    // Page Title
    'page.title': 'SkyReserve | Səsli və Rahat Uçuş Rezervasiyası',

    // Navbar & Common
    'nav.mainAria': 'Əsas naviqasiya',
    'nav.flights': 'Uçuşlar',
    'nav.tracking': 'Canlı İzləmə',
    'nav.myTrips': 'Biletlərim',
    'nav.login': 'Giriş',
    'nav.register': 'Qeydiyyat',
    'nav.logout': 'Çıxış',
    'nav.voiceActive': 'Səs: Açıq',
    'nav.voiceMuted': 'Səs: Söndürülüb',
    'nav.voiceTitleActive': 'Səsli köməkçi aktivdir (Səssiz etmək üçün klikləyin)',
    'nav.voiceTitleMuted': 'Səsli köməkçi səssizdir (Aktiv etmək üçün klikləyin)',

    // Landing Hero
    'hero.titlePrefix': 'Uçuşunuzu ',
    'hero.titleGradient': 'Səsinizlə',
    'hero.titleSuffix': ' Kəşf Edin',
    'hero.subtitle': 'Müasir Web Speech API texnologiyası ilə Azərbaycan dilində səsli axtarış, real-vaxt kabin xəritəsi və 10 dəqiqəlik zəmanətli rezervasiya platforması.',
    'hero.btnBook': 'Bilet Axtarışına Başla',
    'hero.btnVoice': 'Səslə Axtarış',
    'hero.scrollDown': 'Təhlükəsizlik və üstünlüklər bölməsinə keçid',
    'hero.scrollDownTitle': 'Aşağı keç',

    // Search Card
    'search.tripOneWay': 'Tək istiqamət',
    'search.tripRound': 'Gediş-Dönüş',
    'search.tabFlights': 'Uçuş Biletləri',
    'search.tabGuarantee': '10 Dəqiqəlik Zəmanətli Rezerv',
    'search.labelOrigin': 'Haradan (Çıxış)',
    'search.placeholderOrigin': 'Bakı (GYD), Şəhər...',
    'search.titleMicOrigin': "Çıxış şəhərini səslə deyin (məs: 'Bakı')",
    'search.swapTooltip': 'Çıxış və təyinat yerlərini dəyiş',
    'search.labelDest': 'Haraya (Təyinat)',
    'search.placeholderDest': 'İstanbul (IST), Şəhər...',
    'search.titleMicDest': "Təyinat şəhərini səslə deyin (məs: 'İstanbul')",
    'search.labelDate': 'Uçuş tarixi',
    'search.titleMicDate': "Uçuş tarixini səslə deyin (məs: 'sabah', '15 dekabr')",
    'search.labelReturnDate': 'Dönüş tarixi',
    'search.titleMicReturnDate': "Dönüş tarixini səslə deyin (məs: '3 gün sonra', '20 dekabr')",
    'search.sameAirportError': 'Çıxış və təyinat aeroportu eyni ola bilməz',
    'search.errOrigin': 'Çıxış aeroportunu seçin',
    'search.errDest': 'Təyinat aeroportunu seçin',
    'search.errDate': 'Uçuş tarixini seçin',
    'search.errDatePast': 'Uçuş tarixi keçmiş ola bilməz',
    'search.errReturnDate': 'Dönüş tarixini seçin',
    'search.errReturnBeforeDeparture': 'Dönüş tarixi gediş tarixindən əvvəl ola bilməz',
    'search.errFormTitle': 'Axtarış xətası',
    'search.errForm': 'Zəhmət olmasa axtarış məlumatlarını düzgün doldurun.',
    'hero.voiceSearchPlaceholder': "Səslə axtar: 'Bakıdan İstanbula sabah 2 nəfər' və ya 'Dubaydan Londona'...",
    'hero.btnSearchFlights': 'Uçuşları Axtar',
    'search.labelPassengers': 'Sərnişin sayı',
    'search.passengerSingle': 'sərnişin',
    'search.passengerPlural': 'sərnişin',
    'search.passengerMinus': 'Sərnişin sayını bir nəfər azalt',
    'search.passengerPlus': 'Sərnişin sayını bir nəfər artır',
    'search.voiceLangGroup': 'Səs tanıma dili',
    'search.titleMicPassengers': "Sərnişin sayını səslə deyin (məs: 'iki nəfər')",
    'search.voicePrompt': 'Səslə axtar ("Bakıdan İstanbula sabah 2 nəfər")',
    'search.voiceTitle': 'Təbii cümlə ilə səsli axtarış',
    'search.btnSubmit': 'Uçuşları Axtar',

    // SkyAssistant (keyword-based FAQ helper, no AI model)
    'assistant.fabLabel': 'SkyAssistant',
    'assistant.title': 'SkyAssistant',
    'assistant.subtitle': 'Sual-cavab köməkçisi',
    'assistant.panelAria': 'SkyAssistant söhbət pəncərəsi',

    // Trust & Security Strip
    'trust.secureTitle': 'Təhlükəsiz test ödənişi',
    'trust.secureDesc': 'Real pul çıxılmır, kart nömrəsi və CVV saxlanmır',
    'trust.holdTitle': '10 Dəqiqəlik Zəmanətli Hold',
    'trust.holdDesc': 'Eyni oturacağa yarışların 100% qarşısının alınması',
    'trust.aiTitle': 'Səsli Rezervasiya',
    'trust.aiDesc': 'Azərbaycan və İngilis dillərində səsli axtarış',

    // Reviews
    'reviews.empty': 'Hələ rəy yoxdur. İlk rəyi siz yaza bilərsiniz.',
    'reviews.loadError': 'Rəyləri yükləmək mümkün olmadı.',
    'reviews.adminButton': 'Admin hesabı ilə rəy yazmaq olmaz',
    'reviews.adminNotice': 'Rəyi yalnız təsdiqlənmiş bileti olan müştəri hesabı yaza bilər. Rəy yazmaq üçün müştəri hesabı ilə daxil olun.',

    // Popular Destinations
    'popular.tag': 'Populyar İstiqamətlər',
    'popular.title': 'Kəşf Ediləcək Ən Gözəl Şəhərlər',
    'popular.subtitle': 'Bakıdan populyar şəhərlərə uçuşlar. Qiymət yaxın 30 gündəki ən ucuz reysə görədir.',
    'popular.priceLabel': 'Ən ucuz reys',
    'popular.priceFrom': '{price} ₼-dan',
    'popular.direct': 'Birbaşa',
    'popular.stopsOne': '1 dayanacaq',
    'popular.stopsMany': '{count} dayanacaq',
    'popular.duration': '{h}s {m}d',
    'flights.pageTitle': 'Uçuş Nəticələri | SkyReserve',
    'flights.loading': 'Yüklənir...',
    'flights.summaryDate': 'Tarix',
    'flights.origin': 'Çıxış',
    'flights.destination': 'Təyinat',
    'flights.filterSortTitle': 'Filtrləmə və çeşidləmə',
    'flights.showFilters': '⚙️ Filtrləri göstər',
    'flights.hideFilters': '✕ Filtrləri gizlət',
    'flights.filtersAria': 'Uçuş filtrləri',
    'flights.filters': 'Filtrlər',
    'flights.reset': 'Sıfırla',
    'flights.stops': 'Dayanacaqlar',
    'flights.stopsAll': 'Bütün uçuşlar',
    'flights.stopsDirectOnly': 'Yalnız birbaşa',
    'flights.stopsMaxOne': 'Maksimum 1 dayanacaq',
    'flights.airlines': 'Aviaşirkətlər',
    'flights.allAirlines': 'Bütün aviaşirkətlər',
    'flights.dataNotLoaded': 'Məlumat yüklənmədi',
    'flights.priceRange': 'Qiymət aralığı (AZN)',
    'flights.priceMin': 'Min ₼',
    'flights.priceMax': 'Maks ₼',
    'flights.apply': 'Tətbiq et',
    'flights.priceRangeError': 'Maksimum qiymət minimum qiymətdən az ola bilməz.',
    'flights.filterErrorTitle': 'Filtr xətası',
    'flights.resultsAria': 'Uçuşların nəticələri',
    'flights.searching': 'Uçuşlar axtarılır...',
    'flights.listen': 'Nəticələri Dinlə',
    'flights.listenTitle': 'Axtarış nəticələrini səslə dinlə',
    'flights.voiceAssistantTitle': 'Səsli Köməkçi',
    'flights.nothingToAnnounce': 'Səsləndiriləcək məlumat yoxdur.',
    'flights.sortLabel': 'Sırala:',
    'flights.sortAria': 'Uçuşları sırala',
    'flights.sortPriceAsc': 'Ən ucuz (AZN)',
    'flights.sortPriceDesc': 'Ən baha (AZN)',
    'flights.sortDepartureAsc': 'Ən tez çıxan saat',
    'flights.sortDepartureDesc': 'Ən gec çıxan saat',
    'flights.sortDurationAsc': 'Ən qısa uçuş müddəti',
    'flights.countOne': '1 reys tapıldı',
    'flights.countMany': '{count} reys tapıldı',
    'flights.countRound': '{out} gediş + {ret} qayıdış reysi tapıldı',
    'flights.announceWithPrice': '{count} uçuş tapıldı. Ən ucuz bilet {price} manatdır.',
    'flights.announce': '{count} uçuş tapıldı.',
    'flights.announceNone': 'Axtarışınıza uyğun heç bir uçuş tapılmadı.',
    'flights.outboundBanner': '🛫 1. Gediş uçuşu: {from} ➔ {to} ({date})',
    'flights.returnBanner': '🛬 2. Qayıdış uçuşu: {from} ➔ {to} ({date})',
    'flights.flightsBadge': '{count} reys',
    'flights.noOutbound': 'Bu tarixdə gediş reysi tapılmadı.',
    'flights.noReturn': 'Bu tarixdə qayıdış reysi tapılmadı.',
    'flights.segmentOutbound': 'Gediş reysi',
    'flights.segmentReturn': 'Qayıdış reysi',
    'flights.seatsLeftOne': '⚠️ Yalnız 1 yer qalıb!',
    'flights.seatsLeftFew': '⚠️ Yalnız {count} yer qalıb!',
    'flights.seatsAvailable': '{count} yer mövcuddur',
    'flights.priceForPassengers': 'ən aşağı: {price} ₼ × {count} sərnişin',
    'flights.pricePerPerson': 'ən aşağı qiymət, adam başına',
    'flights.airlineFallback': 'Aviaşirkət',
    'flights.selectSeat': 'Oturacaq seç ➔',
    'flights.track': '🌍 Canlı İzlə',
    'flights.trackTitle': 'Reysi canlı xəritədə izlə',
    'flights.pagesAria': 'Nəticə səhifələri',
    'flights.prev': '← Əvvəlki',
    'flights.next': 'Növbəti →',
    'flights.emptyTitle': 'Uyğun uçuş tapılmadı',
    'flights.emptyDesc': 'Göstərilən marşrut, tarix və ya filtrlər üzrə hazırda aktiv reys yoxdur. Zəhmət olmasa uçuş tarixini dəyişin və ya filtrləri sıfırlayın.',
    'flights.nextDay': 'Növbəti günə bax (+1 gün) ➔',
    'flights.resetFilters': 'Filtrləri sıfırla',
    'flights.loadErrorCount': 'Reysləri yükləmək mümkün olmadı',
    'flights.loadErrorTitle': 'Uçuşları yükləmək mümkün olmadı',
    'flights.loadErrorDefault': 'Uçuşları yükləmək mümkün olmadı.',
    'flights.retry': 'Yenidən cəhd et',
    'flights.durationHours': '{h} saat',
    'flights.durationMinutes': '{m} dəq',
    'popular.btnSelect': 'Bilet Seç ➔',
    'dest.istanbul': 'İstanbul',
    'country.turkey': '🇹🇷 Türkiyə',
    'dest.dubai': 'Dubay',
    'country.uae': '🇦🇪 Birləşmiş Ərəb Əmirlikləri',
    'dest.london': 'London',
    'country.uk': '🇬🇧 Böyük Britaniya',
    'dest.frankfurt': 'Frankfurt',
    'country.germany': '🇩🇪 Almaniya',

    // Features Section
    'features.aria': 'Sistemin üstünlükləri',
    'features.tag': 'Niyə SkyReserve?',
    'features.title': 'Yüksək Texnologiyalı Səyahət Təcrübəsi',
    'features.subtitle': 'Ənənəvi rezervasiya sistemlərini unudun — səsli əmrlər və qüsursuz etibarlılıq',
    'features.voiceTitle': 'Səsli axtarış',
    'features.voiceDesc': '"Bakıdan İstanbula sabah 2 nəfər" deyin, forma özü dolsun. Chrome brauzerində, Azərbaycan və İngilis dillərində.',
    'features.seatTitle': 'İnteraktiv oturacaq xəritəsi',
    'features.seatDesc': 'Pəncərə, keçid və təcili çıxış yerlərini görün. Seçdiyiniz yerin qiyməti dərhal yenilənir.',
    'features.holdTitle': '10 dəqiqəlik təhlükəsiz tutma',
    'features.holdDesc': '"Davam et və Yeri Kilidlə" düyməsini basanda seçdiyiniz yerlər 10 dəqiqə yalnız sizə ayrılır. Bu müddətdə başqası onları ala bilməz.',
    'features.pricingTitle': 'Şəffaf qiymət',
    'features.pricingDesc': 'Ödənişdən əvvəl yekun məbləğ görünür. Qiymət dəyişərsə sizə xəbər veririk.',
    'features.tripsTitle': 'Biletləriniz bir yerdə',
    'features.tripsDesc': 'Gələcək və keçmiş səfərləriniz, PNR ilə sürətli yoxlama.',
    'features.cancelTitle': 'Aydın ləğv qaydaları',
    'features.cancelDesc': 'Pilləli geri qaytarma: 30+ gün 100%, 20–30 gün 80%, 14–20 gün 60%, 7–14 gün 50%, 1–7 gün 40%, ≤24 saat 20%; uçuşdan sonra qaytarılmır.',

    // Demo Notice & Sample Chips
    'demo.notice': 'Bu demo sistemdir: ödəniş simulyasiyadır, reyslər nümunə məlumatdır.',
    'chips.title': 'Nümunə axtarışlar:',
    'chips.bakuIstanbul': 'Bakı → İstanbul',
    'chips.bakuDubai': 'Bakı → Dubay',
    'chips.bakuFrankfurt': 'Bakı → Frankfurt',
    'chips.istanbulLondon': 'İstanbul → London',

    // How It Works
    'howItWorks.tag': 'Proses',
    'howItWorks.title': 'Necə İşləyir?',
    'howItWorks.subtitle': '4 sadə addımda biletinizi sifariş edin',
    'howItWorks.step1Title': '1. Axtarın',
    'howItWorks.step1Desc': 'Səslə və ya forma ilə istədiyiniz reysi və tarixi dərhal tapın.',
    'howItWorks.step2Title': '2. Yerinizi seçin',
    'howItWorks.step2Desc': 'Kabin sxemində pəncərə və ya keçid yerinizi seçin və 10 dəqiqə kilidləyin.',
    'howItWorks.step3Title': '3. Ödəyin',
    'howItWorks.step3Desc': 'Təhlükəsiz simulyasiya edilmiş kart ödənişi ilə rezervasiyanı tamamlayın.',
    'howItWorks.step4Title': '4. PNR kodunuzu alın',
    'howItWorks.step4Desc': '6 simvollu unikal rezervasiya kodunuzu alın və istənilən vaxt idarə edin.',

    // FAQ Section
    'faqSection.tag': 'Məlumat',
    'faqSection.title': 'Tez-tez Verilən Suallar',
    'faqSection.q1': '10 dəqiqəlik hold nədir?',
    'faqSection.a1': 'Oturacaq xəritəsində yerləri seçib "Davam et və Yeri Kilidlə" düyməsini basdığınız andan həmin yerlər 10 dəqiqə yalnız sizin üçün saxlanılır. Bu müddətdə başqa istifadəçi onları tuta və ya ala bilməz. Sadəcə yer seçmək (düyməni basmadan) onu kilidləmir.',
    'faqSection.q2': 'Biletin ləğvi necə işləyir?',
    'faqSection.a2': 'Biletin geri qaytarılması uçuşa qalan vaxtdan asılı olaraq pilləli qaydada hesablanır: 30 gündən çox — 100%, 20–30 gün — 80%, 14–20 gün — 60%, 7–14 gün — 50%, 1–7 gün — 40%, 24 saat və ya az qaldıqda — 20%. Uçuş başladıqdan sonra bilet ləğv edilmir və ödəniş qaytarılmır.',
    'faqSection.q3': 'Səsli axtarış hansı brauzerlərdə işləyir?',
    'faqSection.a3': 'Səsli axtarış W3C Web Speech API standartını dəstəkləyən Google Chrome və müasir Chromium brauzerlərində işləyir. Digər brauzerlərdə axtarışı adi forma vasitəsilə həyata keçirə bilərsiniz.',
    'faqSection.q4': 'Ödənişlər realdır, yoxsa demo?',
    'faqSection.a4': 'SkyReserve təhsil və nümayiş məqsədli demo sistemdir, bütün ödənişlər simulyasiyadır. Real bank kartınızdan heç bir vəsait çıxılmır.',
    'faqSection.q5': 'Bir şəxsiyyət vəsiqəsi ilə bir neçə bilet almaq olarmı?',
    'faqSection.a5': 'Eyni şəxsiyyət vəsiqəsi (pasport) ilə bir rezervasiyada birdən çox yer, eyni reysə ikinci bilet və ya vaxtları üst-üstə düşən (±2 saat qeydiyyat/transfer buferi daxil) reyslərə bilet almaq olmaz. Lakin aralarındakı fərq 2 saatdan çox olan fərqli reyslərə və ya əvvəlki bilet ləğv edildikdən sonra yenidən bilet ala bilərsiniz.',

    // Auth & Forms
    'auth.loginPageTitle': 'Daxil ol | SkyReserve',
    'auth.loginTitle': 'Daxil ol',
    'auth.loginSubtitle': 'Biletlərinizi idarə etmək və rezervasiya etmək üçün daxil olun',
    'auth.registerPageTitle': 'Qeydiyyatdan keç | SkyReserve',
    'auth.registerTitle': 'Qeydiyyatdan keç',
    'auth.registerSubtitle': 'SkyReserve ilə uçuşlarınızı rahat və sərfəli sifariş edin',
    'auth.firstNameLabel': 'Ad',
    'auth.firstNamePlaceholder': 'Əli',
    'auth.lastNameLabel': 'Soyad',
    'auth.lastNamePlaceholder': 'Məmmədov',
    'auth.emailLabel': 'E-poçt ünvanı',
    'auth.emailPlaceholder': 'ad@example.com',
    'auth.passwordLabel': 'Şifrə',
    'auth.passwordPlaceholder': '••••••••',
    'auth.confirmPasswordLabel': 'Şifrənin təkrarı',
    'auth.showPasswordAria': 'Şifrəni göstər',
    'auth.btnSubmitLogin': 'Daxil ol',
    'auth.btnSubmitRegister': 'Qeydiyyatı tamamla',
    'auth.noAccount': 'Hesabınız yoxdur?',
    'auth.linkRegister': 'Qeydiyyatdan keçin',
    'auth.haveAccount': 'Artıq hesabınız var?',
    'auth.linkLogin': 'Daxil olun',
    'auth.reqLength': 'Ən azı 8 simvol',
    'auth.reqUpper': 'Ən azı 1 böyük hərf (A-Z)',
    'auth.reqLower': 'Ən azı 1 kiçik hərf (a-z)',
    'auth.reqNumber': 'Ən azı 1 rəqəm (0-9)',
    'auth.reqSpecial': 'Ən azı 1 xüsusi simvol (!@#$%...)',

    // Seatmap
    'seatmap.pageTitle': 'Oturacaq Seçimi | SkyReserve',
    'seatmap.back': '← Geri',
    'seatmap.loading': 'Oturacaq xəritəsi yüklənir...',
    'seatmap.tabFirst': 'Birinci Sinif',
    'seatmap.tabBusiness': 'Biznes Sinif',
    'seatmap.tabPremiumEconomy': 'Premium Ekonom',
    'seatmap.tabEconomy': 'Ekonom Sinif',
    'seatmap.rowRange': 'Cərgə {from}–{to}',
    'seatmap.badgeFirst': '💎 BİRİNCİ SİNİF (CƏRGƏ {from}–{to})',
    'seatmap.badgeBusiness': '👑 BİZNES SİNİF (CƏRGƏ {from}–{to})',
    'seatmap.badgePremiumEconomy': '⭐ PREMİUM EKONOM (CƏRGƏ {from}–{to})',
    'seatmap.badgeEconomy': '💺 EKONOM SİNİF (CƏRGƏ {from}–{to})',
    'seatmap.showAllRows': '🌐 Bütün salonu (Cərgə {from}–{to}) göstər',
    'seatmap.showSectionRows': '✕ Bölmələrə qayıt (Yalnız seçilmiş sinfi göstər)',
    'seatmap.holdTimerHeading': 'Yerləriniz rezerv olundu',
    'seatmap.holdTimerSub': 'Ödənişi tamamlamaq üçün qalan vaxt',
    'seatmap.selectionTitle': 'Seçilmiş Yerlər',
    'seatmap.placeholderSelect': 'Zəhmət olmasa təyyarə sxemindən yer seçin',
    'seatmap.totalPriceLabel': 'Cəmi məbləğ:',
    'seatmap.btnContinue': 'Davam et və Yeri Kilidlə',
    'seatmap.btnCheckout': 'Ödənişə keç (Checkout) ➔',
    'seatmap.btnReleaseHold': 'Seçimi dəyiş',
    'seatmap.legendTitle': 'İşarələrin İzahı',
    'seatmap.legendAvailable': 'Boş yer (Seçilə bilər)',
    'seatmap.legendSelected': 'Sizin seçdiyiniz yer',
    'seatmap.legendHeld': 'Başqası tərəfindən tutulan',
    'seatmap.legendOccupied': 'Məşğul yer (Satılıb)',
    'seatmap.legendOccupiedMale': '👨 Kişi sərnişin',
    'seatmap.legendOccupiedFemale': '👩 Qadın sərnişin',
    'seatmap.legendOccupiedChild': '🧒 Uşaq sərnişin',
    'seatmap.occupantMale': 'Kişi sərnişin',
    'seatmap.occupantFemale': 'Qadın sərnişin',
    'seatmap.occupantChild': 'Uşaq sərnişin',
    'seatmap.occupantUnknown': 'Dolu yer',
    'seatmap.exitRow': '◀ Təcili Çıxış',
    'seatmap.exitRowRight': 'Təcili Çıxış ▶',

    // Voice Overlay
    'voice.listening': 'Dinləyirəm...',
    'voice.speakPrompt': 'Danışın...',
    'voice.cancel': 'Səs qəbulunu dayandır',
    'voice.cityNotRecognizedTitle': 'Səs Qəbulu',
    'voice.cityNotRecognized': 'Şəhər adı tanınmadı, yenidən cəhd edin',
    'voice.bothCitiesRequired': "Həm çıxış, həm təyinat şəhərini deyin (məs. 'Bakıdan İstanbula')",
    'voice.notSupportedTitle': 'Səs Dəstəyi',
    'voice.notSupported': 'Brauzeriniz Web Speech API dəstəkləmir. Google Chrome və ya Microsoft Edge tövsiyə olunur.',
    'voice.globalPrompt': 'Danışın... (Məs: "Bakıdan İstanbula sabah iki nəfər")',
    'voice.fieldListening': 'Sahə üçün səs qəbulu...',
    'voice.promptOrigin': 'Çıxış şəhərini deyin (məs: "Bakı")...',
    'voice.promptDest': 'Təyinat şəhərini deyin (məs: "İstanbul")...',
    'voice.promptDate': 'Uçuş tarixini deyin (məs: "sabah", "15 dekabr")...',
    'voice.promptPassengers': 'Sərnişin sayını deyin (məs: "iki nəfər")...',
    'voice.resultTitle': 'Səs qəbulu',
    'voice.recognizedTitle': 'Səs Tanındı',
    'voice.errorTitle': 'Səs tanıma xətası',
    'voice.originSet': 'Çıxış aeroportu təyin edildi: {airport}',
    'voice.destSet': 'Təyinat aeroportu təyin edildi: {airport}',
    'voice.airportNotFound': '"{text}" üçün aeroport tapılmadı. Zəhmət olmasa şəhər adını aydın deyin.',
    'voice.dateSet': 'Uçuş tarixi təyin edildi: {date}',
    'voice.dateNotUnderstood': '"{text}" cümləsindən tarix anlaşıla bilmədi (Məs: "sabah", "15 dekabr").',
    'voice.passengersSet': 'Sərnişin sayı təyin edildi: {count} nəfər',
    'voice.passengersInvalid': '"{text}" üçün etibarlı sərnişin sayı (1-9) təyin edilə bilmədi.',
    'voice.sameCity': 'Çıxış və təyinat eyni şəhər ola bilməz!',
    'voice.queryApplied': 'Səsli axtarış uğurla tətbiq edildi: "{query}"',
    'voice.queryNotUnderstood': '"{query}" cümləsindən axtarış parametrləri tapılmadı. Məs: "Bakıdan İstanbula sabah 2 nəfər"',
    'voice.errNoSpeech': 'Heç bir səs eşidilmədi. Zəhmət olmasa mikrofona daha yaxın danışın.',
    'voice.errNotAllowed': 'Mikrofon icazəsi verilmədi. Zəhmət olmasa brauzer tənzimləmələrindən mikrofona icazə verin.',
    'voice.errAudioCapture': 'Mikrofon tapılmadı və ya audio siqnal qəbul edilə bilmədi.',
    'voice.errNetwork': 'Bulud səs xidmətinə (Google/Edge Speech) qoşulmaq mümkün olmadı. Zəhmət olmasa internet bağlantınızı və mikrofon icazənizi yoxlayın.',
    'voice.errAborted': 'Səs qəbulu dayandırıldı.',
    'voice.errLanguage': 'Seçilmiş dil brauzerinizdə dəstəklənmir.',
    'voice.errGeneric': 'Səs qəbul edilərkən xəta baş verdi. Zəhmət olmasa təkrar cəhd edin.',

    // Footer
    'footer.tagline': 'Aviasiya Rezervasiya Platforması',
    'footer.homeAria': 'SkyReserve Ana Səhifə',
    'footer.emailAria': 'E-poçt ünvanı',
    'footer.desc': 'Web Speech API ilə səsli axtarış imkanı olan aviabilet rezervasiya platforması (tədris layihəsi).',
    'footer.quickLinks': 'Sürətli Keçidlər',
    'footer.linkHome': 'Əsas Səhifə',
    'footer.linkFlights': 'Uçuşlar',
    'footer.linkPopular': 'Populyar İstiqamətlər',
    'footer.linkMyTrips': 'Biletlərim',
    'footer.linkContact': 'Bizimlə Əlaqə',
    'footer.helpCenter': 'Dəstək Mərkəzi',
    'footer.faq': 'Tez-tez Verilən Suallar',
    'footer.payment': 'Təhlükəsiz Ödəniş',
    'footer.refund': 'Biletin Ləğvi və Qaytarılma',
    'footer.hold': '10 Dəqiqəlik Hold Zəmanəti',
    'footer.terms': 'İstifadəçi Şərtləri',
    'footer.newsletter': 'Xəbər Bülleteni',
    'footer.newsletterDesc': 'Demo forma: e-poçt ünvanınız heç yerə göndərilmir və saxlanılmır.',
    'footer.newsletterPlaceholder': 'E-poçt ünvanınızı daxil edin',
    'footer.btnSubscribe': 'Abunə ol',
    'footer.newsletterDemo': 'Bu demo formadır: abunəlik qeydə alınmadı, e-poçt ünvanınız saxlanılmadı.',
    'footer.invalidEmail': 'Zəhmət olmasa etibarlı e-poçt ünvanı daxil edin.',
    'footer.copyright': '© 2026 SkyReserve. Bütün hüquqlar qorunur.',
    'footer.demoBadge': 'Code Academy final layihəsi (demo)',
    'footer.apiDocs': 'API Sənədləri (Scalar)',
    'footer.github': 'GitHub Repozitoriyası',
    'footer.subtitle': 'Web Speech API & Təmiz Arxitektura',

    // Info Pages (FAQ, Terms, Contact)
    'faqPage.badge': 'Dəstək və Kömək Mərkəzi',
    'faqPage.title': 'Sizə Necə Kömək Edə Bilərik?',
    'faqPage.subtitle': 'Səsli axtarış, 10 dəqiqəlik zəmanətli hold, təhlükəsiz ödəniş və biletlərin qaytarılması qaydaları haqqında ətraflı məlumat.',
    'termsPage.badge': 'Hüquqi Şərtlər və Qaydalar',
    'termsPage.subtitle': 'SkyReserve aviasiya rezervasiyası xidmətindən istifadə, məxfilik hüquqları və tərəflərin qarşılıqlı öhdəlikləri.',
    'contactPage.badge': 'Əlaqə (demo)',
    'contactPage.subtitle': 'Bu səhifə demo məqsədlidir: aşağıdakı əlaqə məlumatları nümunədir və forma mesaj göndərmir.',

    // Terms Clauses
    'terms.m1.badge': 'Maddə 1',
    'terms.m1.title': 'Ümumi Müddəalar və Xidmətin Mahiyyəti',
    'terms.m1.text': 'Bu İstifadəçi Şərtləri SkyReserve platforması (bundan sonra "Platforma") ilə xidmətdən istifadə edən fiziki şəxs (bundan sonra "İstifadəçi") arasında yaranan hüquqi münasibətləri tənzimləyir. SkyReserve brauzerin Web Speech API texnologiyasından istifadə edərək istifadəçilərə səsli və vizual formatda uçuş axtarışı, oturacaq seçimi və bilet rezervasiyası imkanı təqdim edir.',
    'terms.m2.badge': 'Maddə 2',
    'terms.m2.title': 'Uçuş Rezervasiyası və Sərnişin Məlumatları',
    'terms.m2.text': 'İstifadəçi rezervasiya zamanı təqdim etdiyi sərnişin məlumatlarının (Ad, Soyad, Doğum tarixi, Pasport nömrəsi və s.) tam, dəqiq və şəxsiyyəti təsdiq edən sənədə uyğun olmasına cavabdehdir. Hava limanında qeydiyyat zamanı sənədlə bilet arasındakı uyğunsuzluqlara görə yaranan gecikmələrə görə daşıyıcı aviaşirkətin qaydaları tətbiq olunur.',
    'terms.m3.badge': 'Maddə 3',
    'terms.m3.title': '10 Dəqiqəlik Zəmanətli Oturacaq Hold Qaydası',
    'terms.m3.text': 'Oturacaq xəritəsində seçilən yerlər İstifadəçi "Davam et və Yeri Kilidlə" düyməsini basdığı andan 10 dəqiqə müddətinə yalnız onun üçün saxlanılır. Bu müddət ərzində başqa heç bir istifadəçi həmin yerləri tuta və ya sifariş edə bilməz. 10 dəqiqə ərzində ödəniş tamamlanmadıqda, yerlər avtomatik azad edilir və digər sərnişinlər üçün yenidən əlçatan olur.',
    'terms.m4.badge': 'Maddə 4',
    'terms.m4.title': 'Ödənişlər, Valyuta və Təhlükəsizlik',
    'terms.m4.text': 'Platformada qiymətlər Azərbaycan Manatı (AZN) ilə göstərilir. Bu demo layihədə ödəniş test (simulyasiya) xidməti ilə həyata keçirilir və real pul çıxılmır. Kart nömrəsi və CVV kodu Platformanın bazasında saxlanılmır.',
    'terms.m5.badge': 'Maddə 5',
    'terms.m5.title': 'Biletin Ləğvi, Dəyişdirilməsi və Geri Qaytarılma',
    'terms.m5.text': 'İstifadəçi aktiv biletini uçuşdan əvvəl "Səfərlərim" bölməsindən ləğv edə bilər. Geri qaytarılan məbləğ uçuşa qalan vaxta görə pilləli hesablanır: 30 gündən çox — 100%, 20–30 gün — 80%, 14–20 gün — 60%, 7–14 gün — 50%, 1–7 gün — 40%, 24 saat və ya az — 20%. Uçuş başladıqdan sonra bilet ləğv edilmir və ödəniş qaytarılmır. Ödəniş simulyasiya olduğu üçün geri qaytarma da sistemdə qeyd olunur, real karta pul köçürülmür.',
    'terms.m6.badge': 'Maddə 6',
    'terms.m6.title': 'Məxfilik və Fərdi Məlumatların Qorunması',
    'terms.m6.text': 'SkyReserve İstifadəçinin fərdi məlumatlarını yalnız biletin rəsmiləşdirilməsi və PNR kodunun təqdim olunması məqsədilə toplayır. Fərdi məlumatlar üçüncü şəxslərə ötürülmür. Bu, tədris (demo) layihəsidir: platforma "Fərdi məlumatlar haqqında" Azərbaycan Respublikasının Qanununa uyğunluq baxımından rəsmi yoxlamadan keçməyib.',

    // FAQ Items
    'faq.q1': 'Səsli axtarış necə işləyir?',
    'faq.a1': 'SkyReserve ən son W3C Web Speech API texnologiyasından istifadə edir. Ana səhifədəki mikrofon düyməsini basaraq Azərbaycan və ya İngilis dilində sərbəst danışa bilərsiniz (məsələn: "Bakıdan İstanbula sabah iki nəfər" və ya "From Dubai to London next Friday"). Sistem təbii dili anında emal edir, şəhərləri, tarixləri və sərnişin sayını avtomatik müəyyənləşdirib sizi birbaşa uçuş nəticələrinə yönləndirir.',
    'faq.q2': 'Bilet sifarişi üçün qeydiyyatdan keçmək mütləqdirmi?',
    'faq.a2': 'Uçuşları axtarmaq və qiymətlərə baxmaq üçün qeydiyyat tələb olunmur. Bilet almaq üçün isə hesabınıza daxil olmalısınız: rezervasiya hesabınıza bağlanır və onu "Səfərlərim" bölməsindən idarə edirsiniz. Biletinizə PNR kodu və soyadınızla daxil olmadan da baxa bilərsiniz.',
    'faq.q3': 'Eyni anda bir neçə sərnişin üçün bilet ala bilərəmmi?',
    'faq.a3': 'Bəli, axtarış kartında sərnişin sayını 1-dən 9-dək artıra bilərsiniz. Oturacaq seçimi mərhələsində hər sərnişin üçün təyyarə salonundan istədiyiniz oturacaqları birgə və ya ayrı seçmək mümkündür.',
    'faq.q4': 'PNR kodu nədir və onu necə istifadə edirəm?',
    'faq.a4': 'PNR (Passenger Name Record) – sifarişinizin unikal 6 simvollu qeydiyyat kodudur (məs: SR8K2F). Ödəniş tamamlandıqdan sonra PNR kodu ekranda göstərilir, səsli köməkçi tərəfindən oxunur və "Biletlərim" kabinetinizdə saxlanılır. Aeroporta yaxınlaşarkən və ya uçuşu ləğv edərkən bu koddan istifadə edirsiniz.',
    'faq.sslTitle': '🛡️ Ödəniş və Məlumat Təhlükəsizliyi',
    'faq.sslText': 'Bu demo layihədə ödəniş test xidməti ilə simulyasiya olunur və kartınızdan real pul çıxılmır. Kart nömrəsi və CVV kodu verilənlər bazasında saxlanılmır, server jurnallarında isə kart nömrəsi gizlədilir. Parollar açıq mətn kimi deyil, hash şəklində saxlanılır. Hesaba giriş JWT tokeni ilə qorunur: biletlər və şəxsi məlumatlar yalnız daxil olmuş istifadəçiyə açıqdır.',
    'faq.cancelTitle': '⚡ 1 Kliklə Biletin Ləğvi',
    'faq.cancelText': 'Planlarınız dəyişibsə, "Səfərlərim" bölməsində aktiv biletinizin yanındakı "Ləğv et" düyməsinə klikləyin. Geri qaytarma uçuşa qalan vaxta görə hesablanır: 30+ gün 100%, 20–30 gün 80%, 14–20 gün 60%, 7–14 gün 50%, 1–7 gün 40%, 24 saat və ya az 20%; uçuşdan sonra qaytarılmır.',
    'faq.refundDurationTitle': '⏱️ Geri Qaytarılan Məbləğ',
    'faq.refundDurationText': 'Ləğvdən əvvəl "Səfərlərim" bölməsində geri qaytarılacaq məbləğ göstərilir və ləğv təsdiqlənən kimi qeyd olunur. Bu demo sistemdə ödəniş simulyasiya olduğu üçün real karta pul köçürülmür.',
    'faq.holdRacingTitle': '🎯 Eyni Oturacağa Yarışların 100% Qarşısının Alınması',
    'faq.holdRacingText': '"Davam et və Yeri Kilidlə" düyməsini basanda server hər seçilmiş yer üçün verilənlər bazasında 10 dəqiqəlik tutma qeydi yaradır. Bazadakı unikal məhdudiyyət eyni reysdə eyni yer üçün ikinci qeydə icazə vermir, ona görə iki istifadəçi eyni yeri eyni anda tuta bilməz.',
    'faq.holdTimerTitle': '⏳ Canlı Geri Sayım Taymeri',
    'faq.holdTimerText': 'Sərnişin məlumatlarını doldurub ödənişi tamamlamaq üçün sizə tam 10 dəqiqə vaxt verilir. Taymer ekranda real vaxt rejimində göstərilir. Vaxt bitdikdə oturacaq ədalətli paylanma prinsipi ilə yenidən satışa açılır.',

    // Contact Items
    'contact.officeLabel': 'Baş Ofis Ünvanı',
    'contact.officeValue': 'Nümunə ünvan (demo layihə)',
    'contact.phoneLabel': 'Qaynar Xətt / Telefon',
    'contact.emailLabel': 'Elektron Poçt',
    'contact.hoursLabel': 'Xidmət Saatları',
    'contact.hoursValue': 'Demo layihə: canlı dəstək xidməti yoxdur',
    'contact.formTitle': 'Bizə Mesaj Göndərin',
    'contact.formSubtitle': 'Demo forma: mesajınız heç yerə göndərilmir və saxlanılmır.',
    'contact.nameLabel': 'Ad və Soyad *',
    'contact.namePlaceholder': 'Məs: Əli Əliyev',
    'contact.emailInputLabel': 'E-poçt ünvanınız *',
    'contact.subjectLabel': 'Müraciət mövzusu',
    'contact.optBooking': 'Uçuş Rezervasiyası və Bilet Alma',
    'contact.optCancel': 'Biletin Ləğvi və Geri Ödəniş',
    'contact.optHold': '10 Dəqiqəlik Hold Zəmanəti haqqında',
    'contact.optVoice': 'Səsli Köməkçi və Web Speech API',
    'contact.optOther': 'Digər Təklif və ya Sual',
    'contact.messageLabel': 'Mesajınız *',
    'contact.messagePlaceholder': 'Sualınızı və ya rəyinizi ətraflı qeyd edin...',
    'contact.btnSend': 'Mesajı Göndər',
    'contact.demoNotSent': 'Bu demo formadır: mesajınız göndərilmədi və saxlanılmadı.',
    'contact.warnFields': 'Zəhmət olmasa bütün tələb olunan xanaları doldurun.',

    // Theme Switcher
    'nav.themeToggle': 'Tema: Ağ / Qara',
    'nav.themeLight': 'Ağ Tema',
    'nav.themeDark': 'Qara Tema',
    'nav.themeLightBtn': 'Ağ',
    'nav.themeDarkBtn': 'Qara',

    // Trips Page
    'trips.title': 'Səfərlərim',
    'trips.subtitle': 'Bütün aktiv, keçmiş və ləğv edilmiş uçuş rezervasiyalarınızı idarə edin',
    'trips.direct': 'Birbaşa uçuş',
    'trips.stopsOne': '1 dayanacaq',
    'trips.stopsMany': '{count} dayanacaq',
    'trips.duration': '{h} saat {m} dəq',
    'trips.btnSearch': 'Yeni Uçuş Axtar',
    'trips.pnrTitle': 'PNR kodu ilə bilet axtarışı',
    'trips.pnrSubtitle': 'Qeydiyyatdan keçmədən biletinizə baxmaq və ya çap etmək üçün',
    'trips.pnrPlaceholder': 'PNR Kodu (məs: X5JP76)',
    'trips.lastnamePlaceholder': 'Sərnişin Soyadı',
    'trips.btnLookup': 'Bax',
    'trips.guestTitle': 'Sistemə daxil olmamısınız',
    'trips.guestDesc': 'Bütün bilet tarixçənizi və aktiv rezervasiyalarınızı vahid siyahıda görmək üçün',
    'trips.guestLogin': 'Daxil olun',
    'trips.guestSuffix': 'və ya yuxarıdakı axtarış paneli vasitəsilə konkret biletinizə baxın.',
    'trips.tabUpcoming': 'Gələcək Uçuşlar',
    'trips.tabPast': 'Keçmiş Uçuşlar',
    'trips.tabCancelled': 'Ləğv Edilmiş',
    'trips.emptyTitle': 'Hələ heç bir biletiniz yoxdur',
    'trips.emptyDesc': 'Yeni uçuş axtararaq səyahətinizi planlaşdıra bilərsiniz.',

    // Checkout Page
    'checkout.backToSeatmap': '← Oturacaq seçimi',
    'checkout.holdBannerTitle': 'Yerləriniz 10 dəqiqə müddətinə rezerv olunub',
    'checkout.holdBannerSub': 'Ödənişi bu vaxt ərzində tamamlayın, əks halda yerlər ləğv ediləcək',
    'checkout.loadingText': 'Rezervasiya və sərnişin məlumatları hazırlanır...',
    'checkout.btnBackSearch': 'Uçuş axtarışına qayıt',
    'checkout.passengerSectionTitle': 'Sərnişin Məlumatları',
    'checkout.contactSectionTitle': 'Əlaqə Məlumatları',
    'checkout.contactHint': 'Rezervasiya üzrə əlaqə məlumatları (e-poçt ünvanı və əlaqə nömrəsi).',
    'checkout.contactEmailLabel': 'E-poçt ünvanı *',
    'checkout.contactPhoneLabel': 'Əlaqə nömrəsi *',
    'checkout.paymentSectionTitle': 'Bank Kartı ilə Ödəniş',
    'checkout.securityBadge': 'Test ödənişi: real pul çıxılmır, kart məlumatları saxlanmır',
    'checkout.cardHolderLabel': 'Kart sahibinin Adı və Soyadı *',
    'checkout.cardHolderPlaceholder': 'AD SOYAD (kart üzərindəki kimi)',
    'checkout.cardNumberLabel': 'Kart nömrəsi *',
    'checkout.cardExpiryLabel': 'Bitmə tarixi (MM/YY) *',
    'checkout.cardCvvLabel': 'CVV / CVC kodu *',
    'checkout.summaryTitle': 'Sifariş Xülasəsi',
    'checkout.promoLabel': '🏷️ Promo kod (Black Friday):',
    'checkout.promoApply': 'Tətbiq et',
    'checkout.totalLabel': 'Cəmi məbləğ:',
    'checkout.btnPay': 'Ödənişi Tamamla',
    'checkout.duplicatePassportError': 'Eyni şəxsiyyət vəsiqəsi ilə bir rezervasiyada birdən çox yer seçilə bilməz.',
    'checkout.conflictTitle': 'Rezervasiya Münaqişəsi (409)',
    'checkout.validationTitle': 'Forma Xətası (400)',

    // Confirmation Page
    'confirm.stepSearch': '✓ 1. Axtarış',
    'confirm.stepFlight': '✓ 2. Reys',
    'confirm.stepSeat': '✓ 3. Yer seçimi',
    'confirm.stepPayment': '✓ 4. Ödəniş',
    'confirm.stepDone': '5. Təsdiq & Bilet',
    'confirm.homeLink': 'Ana Səhifə',
    'confirm.heroTitle': 'Təbrik edirik! Uçuşunuz uğurla təsdiqləndi',
    'confirm.heroSubtitle': "Biletinizi bu səhifədən və ya 'Səfərlərim' bölməsindən yükləyə bilərsiniz.",
    'confirm.ticketAccessLabel': 'Elektron bilet:',
    'confirm.ticketAccessNotice': "Biletinizi bu səhifədən və ya 'Səfərlərim' bölməsindən yükləyə bilərsiniz.",
    'confirm.pnrLabel': 'Rezervasiya nömrəsi (PNR)',
    'confirm.copyText': 'Kopyala',
    'confirm.speakText': 'Dinlə',
    'confirm.statusConfirmed': 'Təsdiqləndi',
    'confirm.btnPrint': 'Bileti Çap Et',
    'confirm.btnMyTrips': 'Biletlərimə Keç',
    'confirm.paymentPaid': 'Ödənildi ✓',
    'confirm.paymentPending': 'Ödəniş gözlənilir',
    'confirm.paymentFailed': 'Ödəniş uğursuz oldu',
    'confirm.paymentRefunded': 'Geri qaytarıldı',
    'confirm.paymentRefundedAmount': 'Geri qaytarıldı ({amount} AZN)',
    'confirm.paymentPaidBookingCancelled': 'Ödənilib, rezervasiya ləğv edilib',
    'confirm.paymentBookingCancelled': 'Rezervasiya ləğv edilib',
    'confirm.paymentUnpaidExpired': 'Ödənilməyib (vaxtı bitib)',
    'confirm.paymentUnknown': 'Ödəniş məlumatı yoxdur',
    'confirm.statusPending': 'Ödəniş gözlənilir',
    'confirm.statusCancelled': 'Ləğv edilib',
    'confirm.statusExpired': 'Vaxtı bitib',
    'confirm.statusCompleted': 'Tamamlanıb',
    'confirm.voiceIntroConfirmed': 'Rezervasiyanız uğurla təsdiqləndi. Sizin PNR kodunuz:',
    'confirm.voiceIntroPending': 'Rezervasiyanız ödəniş gözləyir. Sizin PNR kodunuz:',
    'confirm.voiceIntroCancelled': 'Bu rezervasiya ləğv edilib. PNR kodu:',
    'confirm.voiceIntroExpired': 'Bu rezervasiyanın vaxtı bitib. PNR kodu:',
    'confirm.voiceIntroCompleted': 'Bu səfər tamamlanıb. PNR kodu:',
    'confirm.voiceIntroDefault': 'Sizin PNR rezervasiya kodunuz:',
    'confirm.heroTitlePending': 'Rezervasiyanız ödəniş gözləyir',
    'confirm.heroTitleCancelled': 'Rezervasiya ləğv edilib',
    'confirm.heroTitleExpired': 'Rezervasiyanın vaxtı bitib',
    'confirm.heroTitleCompleted': 'Səfəriniz tamamlanıb',
    'confirm.heroTitleDefault': 'Rezervasiya məlumatları',
    'confirm.heroSubtitlePending': "Ödəniş tamamlandıqdan sonra biletiniz bu səhifədə və 'Səfərlərim' bölməsində görünəcək.",
    'confirm.heroSubtitleCancelled': 'Bu rezervasiya üzrə biletlər artıq etibarlı deyil. Ödəniş və geri qaytarma məlumatı aşağıda göstərilib.',
    'confirm.heroSubtitleExpired': 'Ödəniş vaxtında tamamlanmadığı üçün yerlər buraxılıb. Yeni rezervasiya üçün uçuş axtarın.',
    'confirm.heroSubtitleCompleted': 'Bizimlə uçduğunuz üçün təşəkkür edirik. Səfər məlumatlarınız aşağıda saxlanılır.',
    'confirm.heroSubtitleDefault': 'Rezervasiyanızın məlumatları aşağıda göstərilib.'
  },

  en: {
    // Page Title
    'page.title': 'SkyReserve | Voice-Enabled Seamless Flight Booking',

    // Navbar & Common
    'nav.mainAria': 'Main navigation',
    'nav.flights': 'Flights',
    'nav.tracking': 'Live Tracking',
    'nav.myTrips': 'My Trips',
    'nav.login': 'Sign In',
    'nav.register': 'Register',
    'nav.logout': 'Sign Out',
    'nav.voiceActive': 'Voice: On',
    'nav.voiceMuted': 'Voice: Off',
    'nav.voiceTitleActive': 'Voice Assistant is active (Click to mute)',
    'nav.voiceTitleMuted': 'Voice Assistant is muted (Click to enable)',

    // Landing Hero
    'hero.titlePrefix': 'Explore Flights with ',
    'hero.titleGradient': 'Your Voice',
    'hero.titleSuffix': '',
    'hero.subtitle': 'Next-generation flight search with modern Web Speech API, real-time cabin seat map, and 10-minute guaranteed hold reservation platform.',
    'hero.btnBook': 'Start Flight Search',
    'hero.btnVoice': 'Voice Search',
    'hero.scrollDown': 'Go to the security and benefits section',
    'hero.scrollDownTitle': 'Scroll down',

    // Search Card
    'search.tripOneWay': 'One-way',
    'search.tripRound': 'Round-trip',
    'search.tabFlights': 'Flight Tickets',
    'search.tabGuarantee': '10-Minute Guaranteed Reservation',
    'search.labelOrigin': 'From (Departure)',
    'search.placeholderOrigin': 'Baku (GYD), City...',
    'search.titleMicOrigin': "Speak departure city (e.g., 'Baku')",
    'search.swapTooltip': 'Swap departure and destination',
    'search.labelDest': 'To (Destination)',
    'search.placeholderDest': 'Istanbul (IST), City...',
    'search.titleMicDest': "Speak destination city (e.g., 'Istanbul')",
    'search.labelDate': 'Departure Date',
    'search.titleMicDate': "Speak departure date (e.g., 'tomorrow', 'December 15')",
    'search.labelReturnDate': 'Return Date',
    'search.titleMicReturnDate': "Speak return date (e.g., 'after 3 days', 'December 20')",
    'search.sameAirportError': 'Departure and arrival airports cannot be the same',
    'search.errOrigin': 'Select the departure airport',
    'search.errDest': 'Select the arrival airport',
    'search.errDate': 'Select the departure date',
    'search.errDatePast': 'The departure date cannot be in the past',
    'search.errReturnDate': 'Select the return date',
    'search.errReturnBeforeDeparture': 'The return date cannot be before the departure date',
    'search.errFormTitle': 'Search error',
    'search.errForm': 'Please fill in the search details correctly.',
    'hero.voiceSearchPlaceholder': "Voice search: 'From Baku to Istanbul tomorrow 2 people' or 'Dubai to London'...",
    'hero.btnSearchFlights': 'Search Flights',
    'search.labelPassengers': 'Passengers',
    'search.passengerSingle': 'passenger',
    'search.passengerPlural': 'passengers',
    'search.passengerMinus': 'Decrease passenger count by one',
    'search.passengerPlus': 'Increase passenger count by one',
    'search.voiceLangGroup': 'Speech recognition language',
    'search.titleMicPassengers': "Speak passenger count (e.g., 'two people')",
    'search.voicePrompt': 'Voice search ("From Baku to Istanbul tomorrow 2 people")',
    'search.voiceTitle': 'Voice search with a natural sentence',
    'search.btnSubmit': 'Search Flights',

    // SkyAssistant (keyword-based FAQ helper, no AI model)
    'assistant.fabLabel': 'SkyAssistant',
    'assistant.title': 'SkyAssistant',
    'assistant.subtitle': 'FAQ assistant',
    'assistant.panelAria': 'SkyAssistant chat window',

    // Trust & Security Strip
    'trust.secureTitle': 'Safe Test Payments',
    'trust.secureDesc': 'No real charges; card number and CVV are never stored',
    'trust.holdTitle': '10-Minute Guaranteed Hold',
    'trust.holdDesc': '100% prevention of seat double-booking races',
    'trust.aiTitle': 'Voice-Powered Reservation',
    'trust.aiDesc': 'Natural speech recognition in Azerbaijani & English',

    // Reviews
    'reviews.empty': 'No reviews yet. You can write the first one.',
    'reviews.loadError': 'Reviews could not be loaded.',
    'reviews.adminButton': 'Admin accounts cannot write reviews',
    'reviews.adminNotice': 'Only customer accounts with a confirmed booking can write reviews. Sign in with a customer account to write one.',

    // Popular Destinations
    'popular.tag': 'Popular Destinations',
    'popular.title': 'Top Destinations to Explore',
    'popular.subtitle': 'Flights from Baku to popular cities. Prices show the cheapest flight in the next 30 days.',
    'popular.priceLabel': 'Cheapest flight',
    'popular.priceFrom': 'from {price} ₼',
    'popular.direct': 'Non-stop',
    'popular.stopsOne': '1 stop',
    'popular.stopsMany': '{count} stops',
    'popular.duration': '{h}h {m}m',
    'flights.pageTitle': 'Flight Results | SkyReserve',
    'flights.loading': 'Loading...',
    'flights.summaryDate': 'Date',
    'flights.origin': 'Origin',
    'flights.destination': 'Destination',
    'flights.filterSortTitle': 'Filter and sort',
    'flights.showFilters': '⚙️ Show filters',
    'flights.hideFilters': '✕ Hide filters',
    'flights.filtersAria': 'Flight filters',
    'flights.filters': 'Filters',
    'flights.reset': 'Reset',
    'flights.stops': 'Stops',
    'flights.stopsAll': 'All flights',
    'flights.stopsDirectOnly': 'Non-stop only',
    'flights.stopsMaxOne': 'Up to 1 stop',
    'flights.airlines': 'Airlines',
    'flights.allAirlines': 'All airlines',
    'flights.dataNotLoaded': 'Data could not be loaded',
    'flights.priceRange': 'Price range (AZN)',
    'flights.priceMin': 'Min ₼',
    'flights.priceMax': 'Max ₼',
    'flights.apply': 'Apply',
    'flights.priceRangeError': 'The maximum price cannot be lower than the minimum price.',
    'flights.filterErrorTitle': 'Filter error',
    'flights.resultsAria': 'Flight results',
    'flights.searching': 'Searching flights...',
    'flights.listen': 'Listen to Results',
    'flights.listenTitle': 'Listen to the search results',
    'flights.voiceAssistantTitle': 'Voice Assistant',
    'flights.nothingToAnnounce': 'There is nothing to read out yet.',
    'flights.sortLabel': 'Sort by:',
    'flights.sortAria': 'Sort flights',
    'flights.sortPriceAsc': 'Cheapest (AZN)',
    'flights.sortPriceDesc': 'Most expensive (AZN)',
    'flights.sortDepartureAsc': 'Earliest departure',
    'flights.sortDepartureDesc': 'Latest departure',
    'flights.sortDurationAsc': 'Shortest flight time',
    'flights.countOne': '1 flight found',
    'flights.countMany': '{count} flights found',
    'flights.countRound': '{out} outbound + {ret} return flights found',
    'flights.announceWithPrice': '{count} flights found. The cheapest ticket is {price} manat.',
    'flights.announce': '{count} flights found.',
    'flights.announceNone': 'No flights match your search.',
    'flights.outboundBanner': '🛫 1. Outbound flight: {from} ➔ {to} ({date})',
    'flights.returnBanner': '🛬 2. Return flight: {from} ➔ {to} ({date})',
    'flights.flightsBadge': '{count} flights',
    'flights.noOutbound': 'No outbound flights on this date.',
    'flights.noReturn': 'No return flights on this date.',
    'flights.segmentOutbound': 'Outbound',
    'flights.segmentReturn': 'Return',
    'flights.seatsLeftOne': '⚠️ Only 1 seat left!',
    'flights.seatsLeftFew': '⚠️ Only {count} seats left!',
    'flights.seatsAvailable': '{count} seats available',
    'flights.priceForPassengers': 'lowest: {price} ₼ × {count} passengers',
    'flights.pricePerPerson': 'lowest fare, per person',
    'flights.airlineFallback': 'Airline',
    'flights.selectSeat': 'Select seat ➔',
    'flights.track': '🌍 Track Live',
    'flights.trackTitle': 'Track the flight on the live map',
    'flights.pagesAria': 'Result pages',
    'flights.prev': '← Previous',
    'flights.next': 'Next →',
    'flights.emptyTitle': 'No matching flights',
    'flights.emptyDesc': 'There are no active flights for this route, date or filters. Please change the travel date or reset the filters.',
    'flights.nextDay': 'Check the next day (+1 day) ➔',
    'flights.resetFilters': 'Reset filters',
    'flights.loadErrorCount': 'Could not load flights',
    'flights.loadErrorTitle': 'Could not load flights',
    'flights.loadErrorDefault': 'Could not load flights.',
    'flights.retry': 'Try again',
    'flights.durationHours': '{h}h',
    'flights.durationMinutes': '{m} min',
    'popular.btnSelect': 'Select Flight ➔',
    'dest.istanbul': 'Istanbul',
    'country.turkey': '🇹🇷 Turkey',
    'dest.dubai': 'Dubai',
    'country.uae': '🇦🇪 United Arab Emirates',
    'dest.london': 'London',
    'country.uk': '🇬🇧 United Kingdom',
    'dest.frankfurt': 'Frankfurt',
    'country.germany': '🇩🇪 Germany',

    // Features Section
    'features.aria': 'System features & highlights',
    'features.tag': 'Why SkyReserve?',
    'features.title': 'High-Tech Aviation Experience',
    'features.subtitle': 'Forget legacy booking engines — spoken commands and effortless reliability',
    'features.voiceTitle': 'Voice Search',
    'features.voiceDesc': 'Say "From Baku to Istanbul tomorrow 2 people", and the form fills automatically. In Chrome browser, in Azerbaijani and English.',
    'features.seatTitle': 'Interactive Seat Map',
    'features.seatDesc': 'View window, aisle, and emergency exit seats. The price of your selected seat updates instantly.',
    'features.holdTitle': '10-Minute Guaranteed Hold',
    'features.holdDesc': 'When you press "Continue and Hold Seat", your selected seats are held for you alone for 10 minutes. No one else can take them.',
    'features.pricingTitle': 'Transparent Pricing',
    'features.pricingDesc': 'The final total is displayed before payment. If the price changes, we notify you immediately.',
    'features.tripsTitle': 'Your Trips in One Place',
    'features.tripsDesc': 'Upcoming and past journeys, with rapid lookup via your 6-character PNR code.',
    'features.cancelTitle': 'Clear Cancellation Policy',
    'features.cancelDesc': 'Tiered refunds: 30+ days 100%, 20–30d 80%, 14–20d 60%, 7–14d 50%, 1–7d 40%, ≤24h 20%; non-refundable after departure.',

    // Demo Notice & Sample Chips
    'demo.notice': 'This is a demo system: payments are simulated, flights are sample data.',
    'chips.title': 'Sample searches:',
    'chips.bakuIstanbul': 'Baku → Istanbul',
    'chips.bakuDubai': 'Baku → Dubai',
    'chips.bakuFrankfurt': 'Baku → Frankfurt',
    'chips.istanbulLondon': 'Istanbul → London',

    // How It Works
    'howItWorks.tag': 'Workflow',
    'howItWorks.title': 'How It Works',
    'howItWorks.subtitle': 'Book your flight ticket in 4 simple steps',
    'howItWorks.step1Title': '1. Search',
    'howItWorks.step1Desc': 'Instantly find your desired flight and date via voice command or search input.',
    'howItWorks.step2Title': '2. Select Seat',
    'howItWorks.step2Desc': 'Pick your window or aisle seat on the cabin diagram and lock it for 10 minutes.',
    'howItWorks.step3Title': '3. Pay',
    'howItWorks.step3Desc': 'Complete your booking securely via our simulated payment gateway.',
    'howItWorks.step4Title': '4. Get PNR',
    'howItWorks.step4Desc': 'Receive your 6-character booking reference code and manage your trip anytime.',

    // FAQ Section
    'faqSection.tag': 'Information',
    'faqSection.title': 'Frequently Asked Questions',
    'faqSection.q1': 'What is the 10-minute seat hold?',
    'faqSection.a1': 'From the moment you select seats on the map and press "Continue and Hold Seat", those seats are held for you alone for 10 minutes. During this time no other user can hold or buy them. Just selecting a seat (without pressing the button) does not lock it.',
    'faqSection.q2': 'How does flight cancellation work?',
    'faqSection.a2': 'Refunds follow a tiered schedule based on time remaining before departure: over 30 days — 100%, 20–30 days — 80%, 14–20 days — 60%, 7–14 days — 50%, 1–7 days — 40%, 24 hours or less — 20%. After departure, cancellation is not permitted and no refund is issued.',
    'faqSection.q3': 'Which browsers support voice search?',
    'faqSection.a3': 'Voice search functions in Google Chrome and modern Chromium browsers supporting the W3C Web Speech API. On other browsers, you can easily use the standard search input.',
    'faqSection.q4': 'Is payment processing real or simulated?',
    'faqSection.a4': 'SkyReserve is a demo showcase project and all card payments are fully simulated. No real funds are ever deducted from your bank card.',
    'faqSection.q5': 'Can I buy multiple tickets using one ID / passport?',
    'faqSection.a5': 'With the same ID/passport, you cannot book multiple seats in one booking, a second ticket on the same flight, or overlapping flights (including a ±2-hour check-in and transfer buffer). However, you can book non-overlapping flights more than 2 hours apart, or rebook once a previous ticket is cancelled.',

    // Auth & Forms
    'auth.loginPageTitle': 'Sign In | SkyReserve',
    'auth.loginTitle': 'Sign In',
    'auth.loginSubtitle': 'Sign in to manage your tickets and bookings',
    'auth.registerPageTitle': 'Register | SkyReserve',
    'auth.registerTitle': 'Create an Account',
    'auth.registerSubtitle': 'Book and manage your flights smoothly with SkyReserve',
    'auth.firstNameLabel': 'First Name',
    'auth.firstNamePlaceholder': 'John',
    'auth.lastNameLabel': 'Last Name',
    'auth.lastNamePlaceholder': 'Doe',
    'auth.emailLabel': 'Email Address',
    'auth.emailPlaceholder': 'name@example.com',
    'auth.passwordLabel': 'Password',
    'auth.passwordPlaceholder': '••••••••',
    'auth.confirmPasswordLabel': 'Confirm Password',
    'auth.showPasswordAria': 'Toggle password visibility',
    'auth.btnSubmitLogin': 'Sign In',
    'auth.btnSubmitRegister': 'Complete Registration',
    'auth.noAccount': "Don't have an account?",
    'auth.linkRegister': 'Sign up',
    'auth.haveAccount': 'Already have an account?',
    'auth.linkLogin': 'Sign in',
    'auth.reqLength': 'At least 8 characters',
    'auth.reqUpper': 'At least 1 uppercase letter (A-Z)',
    'auth.reqLower': 'At least 1 lowercase letter (a-z)',
    'auth.reqNumber': 'At least 1 digit (0-9)',
    'auth.reqSpecial': 'At least 1 special character (!@#$%...)',

    // Seatmap
    'seatmap.pageTitle': 'Seat Selection | SkyReserve',
    'seatmap.back': '← Back',
    'seatmap.loading': 'Loading seat map...',
    'seatmap.tabFirst': 'First Class',
    'seatmap.tabBusiness': 'Business Class',
    'seatmap.tabPremiumEconomy': 'Premium Economy',
    'seatmap.tabEconomy': 'Economy Class',
    'seatmap.rowRange': 'Rows {from}–{to}',
    'seatmap.badgeFirst': '💎 FIRST CLASS (ROWS {from}–{to})',
    'seatmap.badgeBusiness': '👑 BUSINESS CLASS (ROWS {from}–{to})',
    'seatmap.badgePremiumEconomy': '⭐ PREMIUM ECONOMY (ROWS {from}–{to})',
    'seatmap.badgeEconomy': '💺 ECONOMY CLASS (ROWS {from}–{to})',
    'seatmap.showAllRows': '🌐 Show all cabin rows (Rows {from}–{to})',
    'seatmap.showSectionRows': '✕ Return to cabin classes (Show selected only)',
    'seatmap.holdTimerHeading': 'Your seats are held',
    'seatmap.holdTimerSub': 'Time remaining to complete payment',
    'seatmap.selectionTitle': 'Selected Seats',
    'seatmap.placeholderSelect': 'Please select your seat from the cabin map',
    'seatmap.totalPriceLabel': 'Total price:',
    'seatmap.btnContinue': 'Continue and Hold Seat',
    'seatmap.btnCheckout': 'Proceed to Checkout ➔',
    'seatmap.btnReleaseHold': 'Change Selection',
    'seatmap.legendTitle': 'Seat Legend',
    'seatmap.legendAvailable': 'Available (Selectable)',
    'seatmap.legendSelected': 'Your selected seat',
    'seatmap.legendHeld': 'Held by another passenger',
    'seatmap.legendOccupied': 'Occupied (Sold)',
    'seatmap.legendOccupiedMale': '👨 Male passenger',
    'seatmap.legendOccupiedFemale': '👩 Female passenger',
    'seatmap.legendOccupiedChild': '🧒 Child passenger',
    'seatmap.occupantMale': 'Male passenger',
    'seatmap.occupantFemale': 'Female passenger',
    'seatmap.occupantChild': 'Child passenger',
    'seatmap.occupantUnknown': 'Occupied seat',
    'seatmap.exitRow': '◀ Exit Row',
    'seatmap.exitRowRight': 'Exit Row ▶',

    // Voice Overlay
    'voice.listening': 'Listening...',
    'voice.speakPrompt': 'Speak now...',
    'voice.cancel': 'Stop voice input',
    'voice.cityNotRecognizedTitle': 'Voice Input',
    'voice.cityNotRecognized': 'City name not recognized, please try again',
    'voice.bothCitiesRequired': "Say both the departure and destination city (e.g. 'From Baku to Istanbul')",
    'voice.notSupportedTitle': 'Voice Support',
    'voice.notSupported': 'Your browser does not support the Web Speech API. Google Chrome or Microsoft Edge is recommended.',
    'voice.globalPrompt': 'Speak now... (e.g. "From Baku to Istanbul tomorrow two passengers")',
    'voice.fieldListening': 'Listening for this field...',
    'voice.promptOrigin': 'Say the departure city (e.g. "Baku")...',
    'voice.promptDest': 'Say the destination city (e.g. "Istanbul")...',
    'voice.promptDate': 'Say the departure date (e.g. "tomorrow", "15 December")...',
    'voice.promptPassengers': 'Say the number of passengers (e.g. "two passengers")...',
    'voice.resultTitle': 'Voice input',
    'voice.recognizedTitle': 'Voice Recognized',
    'voice.errorTitle': 'Speech recognition error',
    'voice.originSet': 'Departure airport set: {airport}',
    'voice.destSet': 'Arrival airport set: {airport}',
    'voice.airportNotFound': 'No airport found for "{text}". Please say the city name clearly.',
    'voice.dateSet': 'Departure date set: {date}',
    'voice.dateNotUnderstood': 'Could not understand a date from "{text}" (e.g. "tomorrow", "15 December").',
    'voice.passengersSet': 'Number of passengers set: {count}',
    'voice.passengersInvalid': 'Could not get a valid number of passengers (1-9) from "{text}".',
    'voice.sameCity': 'The departure and arrival city cannot be the same!',
    'voice.queryApplied': 'Voice search applied: "{query}"',
    'voice.queryNotUnderstood': 'No search details found in "{query}". E.g. "From Baku to Istanbul tomorrow 2 passengers"',
    'voice.errNoSpeech': 'No speech was heard. Please speak closer to the microphone.',
    'voice.errNotAllowed': 'Microphone permission was not granted. Please allow the microphone in your browser settings.',
    'voice.errAudioCapture': 'No microphone was found or no audio signal could be captured.',
    'voice.errNetwork': 'Could not connect to the cloud speech service (Google/Edge Speech). Please check your internet connection and microphone permission.',
    'voice.errAborted': 'Voice input was stopped.',
    'voice.errLanguage': 'The selected language is not supported by your browser.',
    'voice.errGeneric': 'An error occurred during voice input. Please try again.',

    // Footer
    'footer.tagline': 'Aviation Platform',
    'footer.homeAria': 'SkyReserve Home Page',
    'footer.emailAria': 'Email address',
    'footer.desc': 'An airline reservation platform with voice search powered by the Web Speech API (educational project).',
    'footer.quickLinks': 'Quick Links',
    'footer.linkHome': 'Home',
    'footer.linkFlights': 'Flights',
    'footer.linkPopular': 'Popular Destinations',
    'footer.linkMyTrips': 'My Trips',
    'footer.linkContact': 'Contact Us',
    'footer.helpCenter': 'Help Center',
    'footer.faq': 'FAQs',
    'footer.payment': 'Secure Payment',
    'footer.refund': 'Returns & Refunds',
    'footer.hold': '10-Minute Hold Guarantee',
    'footer.terms': 'Terms of Service',
    'footer.newsletter': 'Our Newsletter',
    'footer.newsletterDesc': 'Demo form: your email address is not sent or stored anywhere.',
    'footer.newsletterPlaceholder': 'Enter Your Email Here',
    'footer.btnSubscribe': 'Subscribe',
    'footer.newsletterDemo': 'This is a demo form: no subscription was made and your email was not saved.',
    'footer.invalidEmail': 'Please enter a valid email address.',
    'footer.copyright': '© 2026 SkyReserve. All rights reserved.',
    'footer.demoBadge': 'Code Academy final project (demo)',
    'footer.apiDocs': 'API Docs (Scalar)',
    'footer.github': 'GitHub Repository',
    'footer.subtitle': 'Web Speech API & Clean Architecture',

    // Info Pages (FAQ, Terms, Contact)
    'faqPage.badge': 'Support & Help Center',
    'faqPage.title': 'How Can We Help You?',
    'faqPage.subtitle': 'Detailed information about voice search, 10-minute guaranteed hold, secure payment, and refund policies.',
    'termsPage.badge': 'Legal Terms & Conditions',
    'termsPage.subtitle': 'Usage guidelines, privacy rights, and mutual obligations for SkyReserve flight booking service.',
    'contactPage.badge': 'Contact (demo)',
    'contactPage.subtitle': 'This page is for demo purposes: the contact details below are samples and the form does not send messages.',

    // Terms Clauses
    'terms.m1.badge': 'Clause 1',
    'terms.m1.title': 'General Provisions & Scope of Service',
    'terms.m1.text': 'These Terms of Service govern the legal relationship between the SkyReserve platform ("Platform") and the individual utilizing the service ("User"). SkyReserve uses the browser Web Speech API to provide users with voice-driven and visual flight search, seat selection, and ticket reservations.',
    'terms.m2.badge': 'Clause 2',
    'terms.m2.title': 'Flight Booking & Passenger Information',
    'terms.m2.text': 'The User is solely responsible for ensuring that all passenger details provided during booking (First Name, Last Name, Date of Birth, Passport Number, etc.) are complete, accurate, and match official travel identification. Inconsistencies detected at airport check-in are governed by the respective operating airline policies.',
    'terms.m3.badge': 'Clause 3',
    'terms.m3.title': '10-Minute Guaranteed Seat Hold Policy',
    'terms.m3.text': 'Seats selected on the seat map are held exclusively for the User for 10 minutes from the moment the User presses "Continue and Hold Seat". During this window, no other user can hold or book those seats. If payment is not completed within 10 minutes, the seats are released automatically and become available to other passengers again.',
    'terms.m4.badge': 'Clause 4',
    'terms.m4.title': 'Payments, Currency & Security',
    'terms.m4.text': 'Prices on the platform are shown in Azerbaijani Manat (AZN). In this demo project payments are processed by a test (simulated) service and no real money is charged. Card numbers and CVV codes are not stored in the Platform database.',
    'terms.m5.badge': 'Clause 5',
    'terms.m5.title': 'Ticket Cancellation, Changes & Refunds',
    'terms.m5.text': 'Users can cancel an active ticket before departure from the "My Trips" page. The refund is tiered by the time left before departure: more than 30 days — 100%, 20–30 days — 80%, 14–20 days — 60%, 7–14 days — 50%, 1–7 days — 40%, 24 hours or less — 20%. After departure a ticket cannot be cancelled and nothing is refunded. Because payments are simulated, the refund is recorded in the system and no real money is sent to a card.',
    'terms.m6.badge': 'Clause 6',
    'terms.m6.title': 'Privacy & Personal Data Protection',
    'terms.m6.text': 'SkyReserve collects personal information only to issue tickets and PNR codes. Personal data is not shared with third parties. This is an educational (demo) project: the platform has not been formally reviewed for compliance with data protection laws.',

    // FAQ Items
    'faq.q1': 'How does voice search work?',
    'faq.a1': 'SkyReserve uses the latest W3C Web Speech API technology. Press the microphone button on the home page and speak naturally in Azerbaijani or English (e.g. "From Baku to Istanbul tomorrow 2 people" or "From Dubai to London next Friday"). The system parses spoken language in real-time to detect origin, destination, dates, and passengers, routing you directly to matching flights.',
    'faq.q2': 'Is registration required to book a flight?',
    'faq.a2': 'You can search flights and view fares without an account. To buy a ticket you need to sign in: the booking is linked to your account and you manage it from "My Trips". You can also view a booking without signing in, using its PNR code and your last name.',
    'faq.q3': 'Can I book tickets for multiple passengers at once?',
    'faq.a3': 'Yes, you can select between 1 and 9 passengers in the search form. During seat selection, you can pick adjacent or preferred seats in the aircraft cabin for each passenger.',
    'faq.q4': 'What is a PNR code and how do I use it?',
    'faq.a4': 'A PNR (Passenger Name Record) is your unique 6-character booking reference code (e.g., SR8K2F). Once payment succeeds, it appears on screen, is announced by the voice assistant, and is saved in your "My Trips" account for check-in or cancellation.',
    'faq.sslTitle': '🛡️ Payment & Data Security',
    'faq.sslText': 'In this demo project payments are simulated by a test service and no real money is taken from your card. Card numbers and CVV codes are not stored in the database, and card numbers are masked in server logs. Passwords are stored as hashes, never as plain text. Signing in is protected with a JWT token: bookings and personal data are available only to the signed-in user.',
    'faq.cancelTitle': '⚡ 1-Click Ticket Cancellation',
    'faq.cancelText': 'If your travel plans change, open "My Trips" and click "Cancel" next to your active booking. Refunds are tiered by time before departure: 30+ days 100%, 20–30 days 80%, 14–20 days 60%, 7–14 days 50%, 1–7 days 40%, 24 hours or less 20%; no refund after departure.',
    'faq.refundDurationTitle': '⏱️ Refund Amount',
    'faq.refundDurationText': 'Before you cancel, "My Trips" shows the amount that will be refunded, and it is recorded as soon as the cancellation is confirmed. Because payments are simulated in this demo system, no real money is sent back to a card.',
    'faq.holdRacingTitle': '🎯 100% Prevention of Seat Race Conflicts',
    'faq.holdRacingText': 'When you press "Continue and Hold Seat", the server creates a 10-minute hold record in the database for each selected seat. A unique constraint in the database allows only one hold per seat on a flight, so two users cannot hold the same seat at the same time.',
    'faq.holdTimerTitle': '⏳ Live Countdown Timer',
    'faq.holdTimerText': 'You have a full 10-minute window to enter passenger details and finalize payment with a live countdown display. Expired holds automatically release the seat for fair public re-selection.',

    // Contact Items
    'contact.officeLabel': 'Headquarters Address',
    'contact.officeValue': 'Sample address (demo project)',
    'contact.phoneLabel': 'Hotline & Telephone',
    'contact.emailLabel': 'Email Address',
    'contact.hoursLabel': 'Operating Hours',
    'contact.hoursValue': 'Demo project: there is no live support service',
    'contact.formTitle': 'Send Us a Message',
    'contact.formSubtitle': 'Demo form: your message is not sent or stored anywhere.',
    'contact.nameLabel': 'Full Name *',
    'contact.namePlaceholder': 'e.g., John Smith',
    'contact.emailInputLabel': 'Your Email Address *',
    'contact.subjectLabel': 'Inquiry Subject',
    'contact.optBooking': 'Flight Booking & Reservations',
    'contact.optCancel': 'Cancellation & Refunds',
    'contact.optHold': '10-Minute Seat Hold Inquiries',
    'contact.optVoice': 'Voice Assistant & Web Speech API',
    'contact.optOther': 'Other General Inquiries',
    'contact.messageLabel': 'Your Message *',
    'contact.messagePlaceholder': 'Please describe your request or feedback in detail...',
    'contact.btnSend': 'Send Message',
    'contact.demoNotSent': 'This is a demo form: your message was not sent or saved.',
    'contact.warnFields': 'Please fill in all required fields.',

    // Theme Switcher
    'nav.themeToggle': 'Theme: Light / Dark',
    'nav.themeLight': 'Light Mode',
    'nav.themeDark': 'Dark Mode',
    'nav.themeLightBtn': 'Light',
    'nav.themeDarkBtn': 'Dark',

    // Trips Page
    'trips.title': 'My Trips',
    'trips.subtitle': 'Manage all your upcoming, completed, and cancelled flight bookings',
    'trips.direct': 'Non-stop',
    'trips.stopsOne': '1 stop',
    'trips.stopsMany': '{count} stops',
    'trips.duration': '{h}h {m}m',
    'trips.btnSearch': 'Search New Flight',
    'trips.pnrTitle': 'Quick PNR Lookup',
    'trips.pnrSubtitle': 'View or print your ticket without signing in',
    'trips.pnrPlaceholder': 'PNR Code (e.g. X5JP76)',
    'trips.lastnamePlaceholder': 'Passenger Last Name',
    'trips.btnLookup': 'Lookup',
    'trips.guestTitle': 'You are not signed in',
    'trips.guestDesc': 'To view your complete booking history and active reservations,',
    'trips.guestLogin': 'Sign In',
    'trips.guestSuffix': 'or use the search box above to view a specific reservation.',
    'trips.tabUpcoming': 'Upcoming Flights',
    'trips.tabPast': 'Past Flights',
    'trips.tabCancelled': 'Cancelled',
    'trips.emptyTitle': 'No bookings found',
    'trips.emptyDesc': 'Search for flights to plan your next journey.',

    // Checkout Page
    'checkout.backToSeatmap': '← Seat Selection',
    'checkout.holdBannerTitle': 'Your seats are held for 10 minutes',
    'checkout.holdBannerSub': 'Complete payment within this time, otherwise seats will be released',
    'checkout.loadingText': 'Preparing reservation and passenger details...',
    'checkout.btnBackSearch': 'Back to flight search',
    'checkout.passengerSectionTitle': 'Passenger Details',
    'checkout.contactSectionTitle': 'Contact Information',
    'checkout.contactHint': 'Contact details for your reservation (email address and phone number).',
    'checkout.contactEmailLabel': 'Email Address *',
    'checkout.contactPhoneLabel': 'Phone Number *',
    'checkout.paymentSectionTitle': 'Card Payment',
    'checkout.securityBadge': 'Test payment: no real charge, card details are not stored',
    'checkout.cardHolderLabel': 'Cardholder Full Name *',
    'checkout.cardHolderPlaceholder': 'FULL NAME (as printed on card)',
    'checkout.cardNumberLabel': 'Card Number *',
    'checkout.cardExpiryLabel': 'Expiry Date (MM/YY) *',
    'checkout.cardCvvLabel': 'CVV / CVC Code *',
    'checkout.summaryTitle': 'Order Summary',
    'checkout.promoLabel': '🏷️ Promo code (Black Friday):',
    'checkout.promoApply': 'Apply',
    'checkout.totalLabel': 'Total Amount:',
    'checkout.btnPay': 'Pay & Confirm Booking',
    'checkout.duplicatePassportError': 'You cannot select multiple seats in the same booking using the same passport/ID number.',
    'checkout.conflictTitle': 'Booking Conflict (409)',
    'checkout.validationTitle': 'Validation Error (400)',

    // Confirmation Page
    'confirm.stepSearch': '✓ 1. Search',
    'confirm.stepFlight': '✓ 2. Flight',
    'confirm.stepSeat': '✓ 3. Seat Selection',
    'confirm.stepPayment': '✓ 4. Payment',
    'confirm.stepDone': '5. Confirmation & Ticket',
    'confirm.homeLink': 'Home',
    'confirm.heroTitle': 'Congratulations! Your flight is confirmed',
    'confirm.heroSubtitle': "You can download your ticket from this page or from the 'My Trips' section.",
    'confirm.ticketAccessLabel': 'E-Ticket:',
    'confirm.ticketAccessNotice': "You can download your ticket from this page or from the 'My Trips' section.",
    'confirm.pnrLabel': 'Booking Reference (PNR)',
    'confirm.copyText': 'Copy',
    'confirm.speakText': 'Listen',
    'confirm.statusConfirmed': 'Confirmed',
    'confirm.btnPrint': 'Print Ticket',
    'confirm.btnMyTrips': 'Go to My Trips',
    'confirm.paymentPaid': 'Paid ✓',
    'confirm.paymentPending': 'Payment pending',
    'confirm.paymentFailed': 'Payment failed',
    'confirm.paymentRefunded': 'Refunded',
    'confirm.paymentRefundedAmount': 'Refunded ({amount} AZN)',
    'confirm.paymentPaidBookingCancelled': 'Paid, booking cancelled',
    'confirm.paymentBookingCancelled': 'Booking cancelled',
    'confirm.paymentUnpaidExpired': 'Not paid (expired)',
    'confirm.paymentUnknown': 'No payment information',
    'confirm.statusPending': 'Payment pending',
    'confirm.statusCancelled': 'Cancelled',
    'confirm.statusExpired': 'Expired',
    'confirm.statusCompleted': 'Completed',
    'confirm.voiceIntroConfirmed': 'Your booking is confirmed. Your PNR code is:',
    'confirm.voiceIntroPending': 'Your booking is awaiting payment. Your PNR code is:',
    'confirm.voiceIntroCancelled': 'This booking has been cancelled. PNR code:',
    'confirm.voiceIntroExpired': 'This booking has expired. PNR code:',
    'confirm.voiceIntroCompleted': 'This trip is completed. PNR code:',
    'confirm.voiceIntroDefault': 'Your PNR booking code is:',
    'confirm.heroTitlePending': 'Your booking is awaiting payment',
    'confirm.heroTitleCancelled': 'Booking cancelled',
    'confirm.heroTitleExpired': 'Booking expired',
    'confirm.heroTitleCompleted': 'Your trip is completed',
    'confirm.heroTitleDefault': 'Booking details',
    'confirm.heroSubtitlePending': "Your ticket will appear on this page and in 'My Trips' once payment is completed.",
    'confirm.heroSubtitleCancelled': 'Tickets for this booking are no longer valid. Payment and refund details are shown below.',
    'confirm.heroSubtitleExpired': 'Payment was not completed in time, so the seats were released. Search flights to make a new booking.',
    'confirm.heroSubtitleCompleted': 'Thank you for flying with us. Your trip details remain available below.',
    'confirm.heroSubtitleDefault': 'Your booking details are shown below.'
  }
};

class I18nManager {
  constructor() {
    this.currentLang = this.getInitialLanguage();
  }

  getInitialLanguage() {
    try {
      const stored = localStorage.getItem(STORAGE_KEY);
      if (stored && SUPPORTED_LANGUAGES.includes(stored)) {
        return stored;
      }
    } catch {
      // Ignore
    }
    return DEFAULT_LANGUAGE;
  }

  getLanguage() {
    return this.currentLang;
  }

  setLanguage(lang) {
    if (!SUPPORTED_LANGUAGES.includes(lang)) {
      lang = DEFAULT_LANGUAGE;
    }

    this.currentLang = lang;

    try {
      localStorage.setItem(STORAGE_KEY, lang);
    } catch {
      // Ignore
    }

    // Update document HTML lang attribute
    document.documentElement.lang = lang;

    // Sync speech recognition language
    speechRecognition.setLanguage(lang === 'en' ? 'en-US' : 'az-AZ');

    // Update DOM elements
    this.applyTranslations();

    // Dispatch custom event for reactive listeners
    window.dispatchEvent(new CustomEvent('languagechange', {
      detail: { lang }
    }));

    return lang;
  }

  t(key, fallback = '') {
    const langDict = translations[this.currentLang] || translations[DEFAULT_LANGUAGE];
    return langDict[key] !== undefined ? langDict[key] : (fallback || key);
  }

  /**
   * Translates a key and fills {name} placeholders, e.g. tf('seatmap.rowRange', { from: 1, to: 30 }).
   */
  tf(key, params = {}, fallback = '') {
    return this.t(key, fallback).replace(/\{(\w+)\}/g, (match, name) =>
      params[name] !== undefined ? String(params[name]) : match
    );
  }

  applyTranslations(root = document) {
    if (!root) return;

    // 0. Update Page Title
    const pageTitleEl = root.querySelector('[data-i18n-page-title]');
    if (pageTitleEl) {
      document.title = this.t(pageTitleEl.getAttribute('data-i18n-page-title'));
    } else {
      const pageTitle = this.t('page.title');
      if (pageTitle && document.title && (window.location.pathname.endsWith('index.html') || window.location.pathname.endsWith('/') || window.location.pathname === '')) {
        document.title = pageTitle;
      }
    }

    // 1. Text elements [data-i18n]
    root.querySelectorAll('[data-i18n]').forEach((el) => {
      const key = el.getAttribute('data-i18n');
      const val = this.t(key);
      if (typeof val === 'string') {
        el.textContent = val;
      }
    });

    // 2. Placeholder elements [data-i18n-placeholder]
    root.querySelectorAll('[data-i18n-placeholder]').forEach((el) => {
      const key = el.getAttribute('data-i18n-placeholder');
      const val = this.t(key);
      if (typeof val === 'string') {
        el.placeholder = val;
      }
    });

    // 3. Title elements [data-i18n-title]
    root.querySelectorAll('[data-i18n-title]').forEach((el) => {
      const key = el.getAttribute('data-i18n-title');
      const val = this.t(key);
      if (typeof val === 'string') {
        el.title = val;
      }
    });

    // 4. Aria-label elements [data-i18n-aria]
    root.querySelectorAll('[data-i18n-aria]').forEach((el) => {
      const key = el.getAttribute('data-i18n-aria');
      const val = this.t(key);
      if (typeof val === 'string') {
        el.setAttribute('aria-label', val);
      }
    });

    // 5. Dynamic Passenger Display
    const passengerDisplay = root.querySelector('#passenger-display');
    const passengerInput = root.querySelector('#passenger-count');
    if (passengerDisplay && passengerInput) {
      const count = parseInt(passengerInput.value || '1', 10);
      const word = count === 1 ? this.t('search.passengerSingle') : this.t('search.passengerPlural');
      passengerDisplay.textContent = `${count} ${word}`;
    }
  }

  init() {
    this.setLanguage(this.currentLang);

    // Sync across browser tabs
    window.addEventListener('storage', (e) => {
      if (e.key === STORAGE_KEY && e.newValue && SUPPORTED_LANGUAGES.includes(e.newValue)) {
        if (e.newValue !== this.currentLang) {
          this.setLanguage(e.newValue);
        }
      }
    });
  }
}

export const i18n = new I18nManager();
