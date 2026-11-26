# SkyReserve - Müştəri Portalı Vizual və Responsiv Audit Hesabatı (Day 27 / taste-skill)

Bu sənəd Faza B-nin (Müştəri Portalı) bağlanışı və `v0.2-client` buraxılışı ərəfəsində bütün 7 səhifə üzrə Desktop (1280px), Planşet (768px) və Mobil (360-480px) ekran ölçülərində aparılmış auditin nəticələrini və tapıntılarını əks etdirir.

---

## 📋 Tapıntı Siyahısı (Audit Findings)

### 1. Ümumi & Qlobal Qüsurlar (Global Shell & Tokens)
- **Favicon çatışmazlığı:** Bütün səhifələrdə `<link rel="icon">` yoxdur (`favicon.ico` 404 verir). Vahid `✈️` SVG favicon əlavə edilməlidir.
- **Səhifə Başlıqları Formatı:** Vahid formata gətirilməlidir: `[Səhifə Adı] | SkyReserve`.
- **Sürüşdürmə Zolağı (Scrollbar):** Brauzerin standart qalın boz zolağı əvəzinə zərif, müasir CSS scrollbar təyin edilməlidir.
- **Mobil Toast Bildirişləri:** 375px ekranda kənarlara yapışır, mobil üçün sol-sağ kənar boşluqları və tam qeyri-şəffaf ağ fon verilməlidir.
- **Mobil Menyu Açarı (Hamburger):** Toxunma sahəsi 36px-dən 44px-ə qaldırılmalıdır (WCAG tələbi).

### 2. Axtarış və Uçuşlar (`index.html`, `flights.html`)
- **Sərnişin Sayı Mikrofon İkonu:** `index.html`-də mikrofon ikonası `+` düyməsinin üstünə düşərək basılmasını çətinləşdirir. Səliqəli şəkildə kənara çıxarılmalıdır.
- **Tarix Seçicisi Mikrofon İkonu:** `index.html`-də yerli təqvim ikonunun üstünə düşməməsi üçün sağ tərəfdən lazımi `padding` verilməlidir.
- **Mobil "Uçuşları Axtar" Düyməsi:** 375px ekranda düymə tam enli (`width: 100%`) olmalıdır.
- **Uçuş Nəticələri Xəta Halı:** Serverlə əlaqə kəsildikdə başlıqda "Uçuşlar axtarılır..." qalmamalı, aydın şəkildə "Uçuşlar tapılmadı" yazılmalıdır.
- **Filtr Düymələri Toxunma Sahəsi:** Bütün düymələr minimum 44px yüksəkliyə uyğunlaşdırılmalıdır.

### 3. Oturacaq Xəritəsi və Alış (`seatmap.html`, `checkout.html`)
- **Oturacaq Xəritəsi Xəta Halı:** Reys məlumatı gəlmədikdə başlıqdakı `--- / ---` və mobil sürüşdürmə tövsiyəsi gizlədilməlidir.
- **Checkout Təsdiq və Qorunma:** Qonaq istifadəçilər üçün giriş xəbərdarlığı daha aydın kart dizaynı ilə verilməlidir.

### 4. Bilet Təsdiqi və Səfərlərim (`confirmation.html`, `my-trips.html`)
- **Bilet Təsdiqi 5-Mərhələli Proqres Zolağı:** 375px ekranda addımlar "Ana Səhifə" linkinə sıxışaraq toqquşur. Üfüqi sürüşmə (`overflow-x: auto`) və ya mobil sıxlaşdırma tətbiq edilməlidir.
- **`my-trips.html` Mobil Daşması (Kritik):** 375px ekranda səhifə 418px enə çıxaraq üfüqi scrollbar yaradır. PNR axtarış kartı və kateqoriya tabları `max-width: 100%` ilə məhdudlaşdırılmalıdır.
- **`my-trips.html` Daxil Olmamış İstifadəçi Xəbərdarlığı:** Çılpaq mətn əvəzinə gözəl çərçivəli, zərif fonlu və birbaşa "Daxil Ol" düyməsi olan info-kart dizaynı verilməlidir.
