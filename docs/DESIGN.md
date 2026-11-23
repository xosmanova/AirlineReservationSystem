# SkyReserve: Müştəri Veb Tətbiqi Dizayn Dili və Standartları

Bu sənəd **SkyReserve (Speech-Enabled Airline Reservation System)** istifadəçi saytının (Client)
estetik, vizual və texniki dizayn prinsiplərini müəyyən edir.

Layihə **`taste-skill`** prinsipləri əsasında, heç bir xarici UI framework-dən (React, Tailwind,
Bootstrap, GSAP və s.) istifadə etmədən, **təmiz semantik HTML5, müasir CSS3 (Custom Properties,
Flexbox, Grid) və vanilla ES6+ JavaScript** ilə hazırlanır.

---

## 1. Brend Şəxsiyyəti və Fəlsəfəsi

SkyReserve müasir, etibarlı və yüksək zövqlü aviaşirkət təcrübəsini təmsil edir:
* **Hissiyat:** Təmiz, geniş nəfəs alan, intellektual, premium aviasiya ruhu.
* **Şablonçuluqdan İmtina:** Standart süni intellekt generativ şablonları və ya kobud Bootstrap kartları əvəzinə, fərdiləşdirilmiş, zərif künclü (8px/12px), yumşaq kölgəli və aydın kontrastlı vizual iyerarxiya.
* **Mobil-Birinci (Mobile-First):** Bütün layout və komponentlər ilk növbədə 360px mobil ekranda rahat istifadə üçün dizayn olunur, daha sonra planşet (768px) və masaüstü (1200px) üçün genişlənir.

---

## 2. Rəng Palitrası və Semantika

Rəng sistemi `src/Client/css/tokens.css` faylında CSS dəyişənləri (`var(--...)`) kimi tənzimlənir:

### A. Əsas Brend Rəngləri
* **Dərin Aviasiya Göyü (`--color-navy: #0A2540`):** Naviqasiya zolağı, loqo və əsas başlıqlar.
* **Kral Mavisi (`--color-primary: #0052CC`):** Fəaliyyətə çağırış (CTA) düymələri, aktiv linklər, radio/checkbox vurğuları.
* **Mavi Hover (`--color-primary-hover: #0747A6`):** Düymələrin üzərinə gəldikdə keçid rəngi.
* **Yüngül Mavi Fon (`--color-primary-light: #EBF3FF`):** Seçilmiş oturacaqlar, çip fonları və info blokları.
* **Parlaq Akva (`--color-accent: #00C7E6`):** Uçuş marşrut xətləri, xüsusi vurğular və canlı indikatorlar.

### B. Neytral Səth və Mətn Rəngləri
* **Səhifə Fonu (`--color-bg-page: #F8FAFC`):** Gözü yormayan yumşaq açıq boz fon.
* **Kart Səthi (`--color-bg-card: #FFFFFF`):** Ağ rəngdə qaldırılmış kartlar və formalar.
* **Bordür (`--color-border: #E2E8F0`):** Zərif, diqqət çəkməyən 1px kontur xətləri.
* **Əsas Mətn (`--color-text-main: #0F172A`):** Yüksək oxunaqlılıq üçün dərin şifer qarası (WCAG AAA kontrast).
* **İkinci Dərəcəli Mətn (`--color-text-muted: #64748B`):** Köməkçi məlumatlar, saatlar, aeroport kodları.

### C. Status və Rəy Rəngləri
* **Uğur (`--color-success: #10B981`):** Uğurlu ödəniş, təsdiqlənmiş bilet, aktiv rezervasiya.
* **Xəbərdarlıq / Hold (`--color-warning / --seat-held: #F59E0B`):** 10 dəqiqəlik kilidlənmiş oturacaqlar, vaxt xəbərdarlıqları.
* **Təhlükə / Xəta (`--color-danger: #EF4444`):** Ləğv olunmuş bilet, rədd edilmiş ödəniş, forma xətaları.
* **Dolu Yer (`--seat-occupied: #94A3B8`):** Başqaları tərəfindən alınmış oturacaqlar.

---

## 3. Tipoqrafika və Azərbaycan Əlifbası Standartı

Saytda Azərbaycan dilinin spesifik hərflərinin (**`ə`, `ı`, `ö`, `ğ`, `ç`, `ş`, `ü`**) düzgün və bərabər qalınlıqda göstərilməsi şərtdir:
* **Font Ailəsi:** 
  `--font-family: system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif;`
* **Şrift Ölçüləri:**
  - `12px (--text-xs)`: Badge-lər, oturacaq nömrələri, xəta köməkçi mətni.
  - `14px (--text-sm)`: Form etiketləri (labels), menyu linkləri, köməkçi başlıqlar.
  - `16px (--text-base)`: Əsas oxu mətni, input daxili mətnlər, düymələr.
  - `18px (--text-lg)`: Kart başlıqları, bilet qiyməti indikatoru.
  - `24px (--text-2xl)`: Bölmə başlıqları, modal pəncərə adları.
  - `32px (--text-3xl)`: Hero və əsas səhifə başlığı.

---

## 4. Ölçü, Boşluq (Spacing) və Kölgə Sistemi

4px bazalı bərabər aralıq sistemi:
* `--space-1` (4px), `--space-2` (8px), `--space-3` (12px), `--space-4` (16px), `--space-6` (24px), `--space-8` (32px), `--space-12` (48px).
* **Künc Yuvarlaqlığı (Border Radius):**
  - Düymələr, inputlar: `8px (--radius-md)`
  - Kartlar, modallar: `12px (--radius-lg)`
  - Çiplər, pill düymələri: `9999px (--radius-full)`
* **Kölgələr (Elevations):**
  - `--shadow-sm`: Kartların sakit vəziyyəti (`0 1px 3px rgba(15, 23, 42, 0.08)`).
  - `--shadow-md`: Hover vəziyyətləri (`0 4px 6px -1px rgba(15, 23, 42, 0.1)`).
  - `--shadow-lg`: Modallar və toast bildirişləri (`0 10px 15px -3px rgba(15, 23, 42, 0.12)`).

---

## 5. Baza Komponentlərinin Qaydaları

1. **Düymələr (`.btn`):**
   - Minimum toxunma hədəfi: 44x44px.
   - Vəziyyətlər: Default, Hover, Active, Disabled, Loading (daxili spinner ilə).
2. **Forma Sahələri (`.form-group`, `.form-input`):**
   - Hər bir input mütləq aydın `<label>` ilə müşayiət olunur (yalnız placeholder-dən istifadə qadağandır).
   - Fokus zamanı `2px solid var(--color-primary)` xətti və zərif işıqlanma (`box-shadow`).
   - Xəta halında qırmızı kənar xətt və inputun altında aydın xəta mətni (`.form-error`).
3. **Toast Bildirişləri (`.toast`):**
   - Sağ yuxarı küncdə sabit, ekranda axıcı animasiya ilə görünür.
   - 4 saniyədən sonra avtomatik bağlanır və ya istifadəçi `✕` düyməsi ilə bağlaya bilir.
   - Ekran oxuyucular üçün `role="alert"` atributuna malikdir.
4. **Modal Pəncərələr (`.modal`):**
   - Fonu dumanlandıran (`backdrop-filter: blur(4px)`) qaranlıq örtük.
   - `Escape` düyməsinə basıldıqda və ya kənar sahəyə klik edildikdə bağlanır.
   - Açılan zaman arxa plandakı səhifənin sürüşməsini dondurur (`overflow: hidden`).

---

## 6. Əlçatanlıq (WCAG 2.1 AA) Qaydaları

* Bütün interaktiv elementlər klaviaturanın `Tab` düyməsi ilə seçilə bilir.
* `:focus-visible` olduqda aydın, kontrastlı çərçivə göstərilir.
* Heç bir məlumat (xüsusən oturacaq statusları) tək rənglə ifadə edilmir; rənglə yanaşı ikon və ya aydın mətn mütləqdir.
