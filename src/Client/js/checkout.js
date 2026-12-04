/**
 * SkyReserve - Checkout Controller (Day 23)
 * Orchestrates multi-passenger data collection, real-time input validation,
 * server hold timer countdown, payment processing, and PNR creation.
 */

import { http } from './api/http.js';
import { API_CONFIG } from './api/config.js';
import { initNavbar } from './components/navbar.js';
import { toast } from './components/toast.js';
import { auth } from './auth.js';
import { requireAuth } from './guard.js';
import { i18n } from './utils/i18n.js';
import {
  formatDateTimeInTimeZone,
  getTimeZoneNoteInline
} from './utils/timezone.js';
import {
  renderBaggageSelectOptions,
  renderMealSelectOptions
} from './utils/ticketOptions.js';
import {
  validateName,
  validateEmail,
  validatePhone,
  validatePassport,
  normalizePassport,
  validateDateOfBirth,
  validateCardNumber,
  validateCardExpiry,
  validateCvv
} from './utils/validators.js';

class CheckoutApp {
  constructor() {
    this.urlParams = new URLSearchParams(window.location.search);
    this.flightId = parseInt(this.urlParams.get('flightId') || '0', 10);
    this.passengersCount = Math.max(1, Math.min(9, parseInt(this.urlParams.get('passengers') || '1', 10)));

    // State
    this.flight = null;
    this.seatMapData = null;
    this.myHolds = null;
    this.heldSeatsList = []; // enriched with seat details (price, class)
    this.expectedTotalAmount = 0;
    this.holdTimerInterval = null;
    this.isSubmitting = false;

    // DOM Elements
    this.headerRouteEl = document.getElementById('header-route');
    this.headerFlightNumberEl = document.getElementById('header-flight-number');
    this.headerDateTimeEl = document.getElementById('header-datetime');
    this.btnBackSeatmapEl = document.getElementById('btn-back-seatmap');

    this.holdTimerBannerEl = document.getElementById('hold-timer-banner');
    this.checkoutTimerEl = document.getElementById('checkout-timer');

    this.loadingEl = document.getElementById('checkout-loading');
    this.errorEl = document.getElementById('checkout-error');
    this.errorTextEl = document.getElementById('checkout-error-text');
    this.btnErrorActionEl = document.getElementById('btn-error-action');
    this.mainContentEl = document.getElementById('checkout-main-content');

    this.passengersContainerEl = document.getElementById('passengers-container');
    this.contactEmailEl = document.getElementById('contact-email');
    this.contactEmailErrorEl = document.getElementById('contact-email-error');
    this.contactPhoneEl = document.getElementById('contact-phone');
    this.contactPhoneErrorEl = document.getElementById('contact-phone-error');

    this.cardHolderEl = document.getElementById('card-holder');
    this.cardHolderErrorEl = document.getElementById('card-holder-error');
    this.cardNumberEl = document.getElementById('card-number');
    this.cardNumberErrorEl = document.getElementById('card-number-error');
    this.cardExpiryEl = document.getElementById('card-expiry');
    this.cardExpiryErrorEl = document.getElementById('card-expiry-error');
    this.cardCvvEl = document.getElementById('card-cvv');
    this.cardCvvErrorEl = document.getElementById('card-cvv-error');
    this.cardBrandIconEl = document.getElementById('card-brand-icon');

    this.paymentErrorBannerEl = document.getElementById('payment-error-banner');
    this.paymentErrorTitleEl = document.getElementById('payment-error-title');
    this.paymentErrorMessageEl = document.getElementById('payment-error-message');

    this.summaryRouteEl = document.getElementById('summary-route');
    this.summaryMetaEl = document.getElementById('summary-meta');
    this.summaryDateTimeDisplayEl = document.getElementById('summary-datetime-display');
    this.summarySeatsListEl = document.getElementById('summary-seats-list');
    this.summaryTotalAmountEl = document.getElementById('summary-total-amount');
    this.btnPayEl = document.getElementById('btn-pay');

    this.promoInputEl = document.getElementById('promo-input');
    this.btnApplyPromoEl = document.getElementById('btn-apply-promo');
    this.btnQuickPromoEl = document.getElementById('btn-quick-promo');
    this.promoStatusMsgEl = document.getElementById('promo-status-msg');
    this.appliedPromoCode = null;
    this.discountPercentage = 0; // percent (BLACKFRIDAY = 10)

    this.init();
  }

  async init() {
    initNavbar('#navbar-container');
    i18n.init();
    window.addEventListener('languagechange', () => i18n.applyTranslations());

    // 1. Guard authentication and Customer role
    if (!requireAuth()) {
      return;
    }

    if (auth.isAdmin()) {
      if (this.btnPayEl) {
        this.btnPayEl.disabled = true;
        this.btnPayEl.textContent = 'Admin hesabı ilə bilet alına bilməz';
      }
      this.showFatalError(
        auth.ADMIN_BOOKING_RESTRICTION_MSG,
        API_CONFIG.ADMIN_URL,
        'Admin Portal-a keçid →'
      );
      if (this.btnErrorActionEl) {
        this.btnErrorActionEl.target = '_blank';
        this.btnErrorActionEl.rel = 'noopener noreferrer';
      }
      toast.warning(auth.ADMIN_BOOKING_RESTRICTION_MSG, 'Admin Məhdudiyyəti');
      return;
    }

    if (!this.flightId || isNaN(this.flightId)) {
      this.showFatalError('Uçuş nömrəsi tapılmadı.', 'flights.html', 'Uçuş axtarışına qayıt');
      return;
    }

    if (this.btnBackSeatmapEl) {
      this.btnBackSeatmapEl.href = `seatmap.html?flightId=${this.flightId}&passengers=${this.passengersCount}`;
    }

    this.setupEventListeners();
    await this.loadCheckoutData();
  }

  setupEventListeners() {
    if (this.btnPayEl) {
      this.btnPayEl.addEventListener('click', (e) => {
        e.preventDefault();
        this.handleCheckoutSubmit();
      });
    }

    if (this.btnApplyPromoEl) {
      this.btnApplyPromoEl.addEventListener('click', () => this.handleApplyPromo());
    }

    if (this.btnQuickPromoEl) {
      this.btnQuickPromoEl.addEventListener('click', () => {
        if (this.promoInputEl) {
          this.promoInputEl.value = 'BLACKFRIDAY';
        }
        this.handleApplyPromo();
      });
    }

    if (this.promoInputEl) {
      this.promoInputEl.addEventListener('keydown', (e) => {
        if (e.key === 'Enter') {
          e.preventDefault();
          this.handleApplyPromo();
        }
      });
    }

    // Card Number input formatter (formats as XXXX XXXX XXXX XXXX)
    if (this.cardNumberEl) {
      this.cardNumberEl.addEventListener('input', (e) => {
        let value = e.target.value.replace(/\D/g, '').substring(0, 16);
        let formatted = value.match(/.{1,4}/g)?.join(' ') || value;
        e.target.value = formatted;
        this.detectCardBrand(value);
      });
    }

    // Card Expiry formatter (MM/YY)
    if (this.cardExpiryEl) {
      this.cardExpiryEl.addEventListener('input', (e) => {
        let value = e.target.value.replace(/\D/g, '').substring(0, 4);
        if (value.length >= 3) {
          e.target.value = `${value.substring(0, 2)}/${value.substring(2)}`;
        } else {
          e.target.value = value;
        }
      });
    }

    // Card CVV formatter (numeric only)
    if (this.cardCvvEl) {
      this.cardCvvEl.addEventListener('input', (e) => {
        e.target.value = e.target.value.replace(/\D/g, '').substring(0, 4);
      });
    }

    // Clear payment error banner when editing card fields
    [this.cardHolderEl, this.cardNumberEl, this.cardExpiryEl, this.cardCvvEl].forEach((el) => {
      if (el) {
        el.addEventListener('input', () => this.clearPaymentError());
      }
    });

    window.addEventListener('beforeunload', () => {
      this.clearHoldTimer();
    });
  }

  detectCardBrand(digits) {
    if (!this.cardBrandIconEl) return;
    if (digits.startsWith('4')) {
      this.cardBrandIconEl.textContent = '💳 Visa';
    } else if (digits.startsWith('51') || digits.startsWith('52') || digits.startsWith('53') || digits.startsWith('54') || digits.startsWith('55')) {
      this.cardBrandIconEl.textContent = '💳 MC';
    } else {
      this.cardBrandIconEl.textContent = '💳';
    }
  }

  async loadCheckoutData() {
    this.setLoading(true);

    try {
      // Parallel fetch: Flight Details + Seat Map + My Active Holds
      const [flightRes, seatMapRes, myHoldsRes] = await Promise.all([
        http.get(API_CONFIG.ENDPOINTS.FLIGHT_DETAILS(this.flightId)),
        http.get(API_CONFIG.ENDPOINTS.SEAT_MAP(this.flightId)),
        http.get(API_CONFIG.ENDPOINTS.MY_HOLDS(this.flightId))
      ]);

      this.flight = flightRes;
      this.seatMapData = seatMapRes;
      this.myHolds = myHoldsRes;

      // Validate that user has active holds
      if (!this.myHolds || !this.myHolds.heldSeats || this.myHolds.heldSeats.length === 0 || this.myHolds.remainingSeconds <= 0) {
        this.showFatalError(
          'Aktiv yer rezervasiyanız tapılmadı və ya 10 dəqiqəlik vaxt bitdi. Zəhmət olmasa təyyarə sxemindən yerləri yenidən seçin.',
          `seatmap.html?flightId=${this.flightId}&passengers=${this.passengersCount}`,
          'Oturacaq seçiminə qayıt'
        );
        return;
      }

      // Enrich held seats with price and seatClass from seatMapData
      this.enrichHeldSeats();

      // Start countdown timer
      this.startHoldCountdown(this.myHolds.remainingSeconds, this.myHolds.expiresAtUtc);

      // Render Header, Order Summary, and Passenger Forms
      this.renderHeaderSummary();
      this.renderOrderSummary();
      this.renderPassengerForms();
      this.prefillContactInfo();

      this.setLoading(false);
    } catch (err) {
      console.error('Failed to load checkout data:', err);
      this.showFatalError(
        err.message || 'Məlumatlar yüklənərkən xəta baş verdi.',
        `seatmap.html?flightId=${this.flightId}&passengers=${this.passengersCount}`,
        'Oturacaq seçiminə qayıt'
      );
    }
  }

  /**
   * Seat id -> seat from the seat map response (prices there come from the backend PricingService).
   */
  buildSeatLookup() {
    const seatsMap = new Map();
    if (this.seatMapData && this.seatMapData.rows) {
      this.seatMapData.rows.forEach((row) => {
        row.seats.forEach((seat) => {
          seatsMap.set(seat.id, seat);
        });
      });
    }
    return seatsMap;
  }

  enrichHeldSeats() {
    this.heldSeatsList = [];
    let total = 0;

    const seatsMap = this.buildSeatLookup();

    this.myHolds.heldSeats.forEach((item) => {
      const fullSeat = seatsMap.get(item.seatId);
      const price = fullSeat ? fullSeat.price : (this.seatMapData?.basePrice || 0);
      const seatClass = fullSeat ? fullSeat.seatClass : 'Economy';
      const seatNumber = item.seatNumber || (fullSeat ? fullSeat.seatNumber : `Yer #${item.seatId}`);

      total += price;
      this.heldSeatsList.push({
        seatId: item.seatId,
        seatNumber,
        seatClass,
        price
      });
    });

    this.expectedTotalAmount = parseFloat(total.toFixed(2));
  }

  /**
   * After a 409 PriceChanged: reloads only the seat prices from the backend seat map and recomputes
   * the total with the passenger's baggage, meal and promo choices. Passenger forms, contact and
   * card fields stay as they are. Returns the new total, or null when the prices could not be loaded.
   */
  async refreshSeatPrices() {
    try {
      this.seatMapData = await http.get(API_CONFIG.ENDPOINTS.SEAT_MAP(this.flightId));
    } catch (err) {
      console.error('Failed to refresh seat prices:', err);
      return null;
    }

    const seatsMap = this.buildSeatLookup();
    this.heldSeatsList.forEach((seat) => {
      const fresh = seatsMap.get(seat.seatId);
      if (fresh && typeof fresh.price === 'number') {
        seat.price = fresh.price;
      }
    });

    // Seat rows in the summary only; recalculateTotalWithAncillaries then sets the total and pay button
    this.renderOrderSummary();
    this.recalculateTotalWithAncillaries();
    return this.expectedTotalAmount;
  }

  renderHeaderSummary() {
    if (!this.flight) return;

    const origCity = this.flight.departureAirport?.city || 'Bakı';
    const origCode = this.flight.departureAirport?.iataCode || 'GYD';
    const destCity = this.flight.arrivalAirport?.city || 'Təyinat';
    const destCode = this.flight.arrivalAirport?.iataCode || '---';

    if (this.headerRouteEl) {
      this.headerRouteEl.textContent = `${origCity} (${origCode}) ➔ ${destCity} (${destCode})`;
    }

    if (this.headerFlightNumberEl) {
      const airline = this.flight.airline?.name || this.seatMapData?.airlineName || '';
      this.headerFlightNumberEl.textContent = `${this.flight.flightNumber} • ${airline}`;
    }

    if (this.headerDateTimeEl && this.flight.departureTimeUtc) {
      const tz = this.flight.departureAirport?.timezone;
      const lang = i18n.getLanguage();
      this.headerDateTimeEl.textContent = `${formatDateTimeInTimeZone(this.flight.departureTimeUtc, tz, lang)} (${getTimeZoneNoteInline(tz, lang)})`;
    }
  }

  renderOrderSummary() {
    if (this.summaryRouteEl && this.flight) {
      const orig = this.flight.departureAirport?.city || 'Bakı';
      const dest = this.flight.arrivalAirport?.city || 'Təyinat';
      this.summaryRouteEl.textContent = `${orig} ➔ ${dest}`;
    }

    if (this.summaryMetaEl && this.flight) {
      const airline = this.flight.airline?.name || '';
      this.summaryMetaEl.textContent = `${this.flight.flightNumber} • ${airline}`;
    }

    if (this.summaryDateTimeDisplayEl && this.flight?.departureTimeUtc) {
      const tz = this.flight.departureAirport?.timezone;
      const lang = i18n.getLanguage();
      this.summaryDateTimeDisplayEl.textContent = `${formatDateTimeInTimeZone(this.flight.departureTimeUtc, tz, lang)} (${getTimeZoneNoteInline(tz, lang)})`;
    }

    if (this.summarySeatsListEl) {
      this.summarySeatsListEl.innerHTML = '';
      this.heldSeatsList.forEach((seat) => {
        const row = document.createElement('div');
        row.className = 'summary-seat-row';
        const classAz = seat.seatClass === 'Business' ? 'Biznes' : 'Ekonom';
        row.innerHTML = `
          <span class="summary-seat-label">Oturacaq ${seat.seatNumber} (${classAz})</span>
          <span class="summary-seat-price">${seat.price.toFixed(2)} ₼</span>
        `;
        this.summarySeatsListEl.appendChild(row);
      });
    }

    if (this.summaryTotalAmountEl) {
      this.summaryTotalAmountEl.textContent = `${this.expectedTotalAmount.toFixed(2)} ₼`;
    }

    if (this.btnPayEl) {
      this.btnPayEl.textContent = `Ödənişi Tamamla (${this.expectedTotalAmount.toFixed(2)} ₼)`;
    }
  }

  renderPassengerForms() {
    if (!this.passengersContainerEl) return;
    this.passengersContainerEl.innerHTML = '';

    const currentUser = auth.getUser();

    this.heldSeatsList.forEach((seat, index) => {
      const card = document.createElement('div');
      card.className = 'passenger-card';
      card.dataset.seatId = seat.seatId;

      const classAz = seat.seatClass === 'Business' ? 'Biznes' : 'Ekonom';
      const defaultFirstName = index === 0 ? (currentUser?.firstName || '') : '';
      const defaultLastName = index === 0 ? (currentUser?.lastName || '') : '';

      card.innerHTML = `
        <div class="passenger-card-header">
          <div class="passenger-card-title">
            <span>Sərnişin ${index + 1}</span>
          </div>
          <span class="passenger-seat-badge">
            💺 Yer: ${seat.seatNumber} (${classAz})
          </span>
        </div>

        <div class="form-grid-2 mb-4">
          <div class="form-group mb-0">
            <label for="p_first_name_${seat.seatId}" class="form-label">Ad *</label>
            <input
              type="text"
              id="p_first_name_${seat.seatId}"
              name="firstName"
              class="form-input"
              placeholder="Məsələn: Əli"
              value="${this.escapeHtml(defaultFirstName)}"
              required
            />
            <div class="form-error" id="p_first_name_error_${seat.seatId}"></div>
          </div>

          <div class="form-group mb-0">
            <label for="p_last_name_${seat.seatId}" class="form-label">Soyad *</label>
            <input
              type="text"
              id="p_last_name_${seat.seatId}"
              name="lastName"
              class="form-input"
              placeholder="Məsələn: Məmmədov"
              value="${this.escapeHtml(defaultLastName)}"
              required
            />
            <div class="form-error" id="p_last_name_error_${seat.seatId}"></div>
          </div>
        </div>

        <div class="form-grid-2">
          <div class="form-group mb-0">
            <label for="p_passport_${seat.seatId}" class="form-label">Şəxsiyyət vəsiqəsi / Pasport nömrəsi *</label>
            <input
              type="text"
              id="p_passport_${seat.seatId}"
              name="passportNumber"
              class="form-input p-passport-input"
              placeholder="Məsələn: AZE12345678 və ya AA1234567"
              maxlength="30"
              required
            />
            <div class="form-error" id="p_passport_error_${seat.seatId}"></div>
          </div>

          <div class="form-group mb-0">
            <label for="p_dob_${seat.seatId}" class="form-label">Doğum tarixi *</label>
            <input
              type="date"
              id="p_dob_${seat.seatId}"
              name="dateOfBirth"
              class="form-input"
              required
            />
            <div class="form-error" id="p_dob_error_${seat.seatId}"></div>
          </div>
        </div>

        <div class="form-grid-3 mt-4" style="display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: var(--space-4); margin-top: var(--space-4); padding-top: var(--space-3); border-top: 1px dashed var(--color-border);">
          <div class="form-group mb-0">
            <label for="p_gender_${seat.seatId}" class="form-label">Cinsiyyət / Tip</label>
            <select id="p_gender_${seat.seatId}" class="form-input p-gender-select">
              <option value="Male">👨 Kişi (Male)</option>
              <option value="Female">👩 Qadın (Female)</option>
              <option value="Child">🧒 Uşaq (Child)</option>
            </select>
          </div>

          <div class="form-group mb-0">
            <label for="p_baggage_${seat.seatId}" class="form-label">Baqaj Çəkisi</label>
            <select id="p_baggage_${seat.seatId}" class="form-input p-ancillary-select" data-seat-id="${seat.seatId}" data-type="baggage">
              ${renderBaggageSelectOptions()}
            </select>
          </div>

          <div class="form-group mb-0">
            <label for="p_meal_${seat.seatId}" class="form-label">Bort Yeməyi</label>
            <select id="p_meal_${seat.seatId}" class="form-input p-ancillary-select" data-seat-id="${seat.seatId}" data-type="meal">
              ${renderMealSelectOptions()}
            </select>
          </div>
        </div>
      `;

      this.passengersContainerEl.appendChild(card);
    });

    this.passengersContainerEl.querySelectorAll('.p-ancillary-select').forEach((sel) => {
      sel.addEventListener('change', () => this.recalculateTotalWithAncillaries());
    });

    this.passengersContainerEl.querySelectorAll('.p-passport-input').forEach((input) => {
      input.addEventListener('input', () => this.checkDuplicatePassportsLive());
    });
  }

  handleApplyPromo() {
    if (!this.promoInputEl) return;
    const code = this.promoInputEl.value.trim().toUpperCase();
    if (!code) {
      this.appliedPromoCode = null;
      this.discountPercentage = 0;
      if (this.promoStatusMsgEl) {
        this.promoStatusMsgEl.style.display = 'none';
      }
      this.recalculateTotalWithAncillaries();
      return;
    }

    if (code === 'BLACKFRIDAY') {
      this.appliedPromoCode = code;
      this.discountPercentage = 10; // percent
      if (this.promoStatusMsgEl) {
        this.promoStatusMsgEl.style.display = 'block';
        this.promoStatusMsgEl.style.color = '#10b981';
        this.promoStatusMsgEl.textContent = '✓ 10% Black Friday bayram endirimi tətbiq edildi!';
      }
      toast.success('Black Friday 10% bayram endirimi tətbiq edildi!');
    } else {
      this.appliedPromoCode = null;
      this.discountPercentage = 0;
      if (this.promoStatusMsgEl) {
        this.promoStatusMsgEl.style.display = 'block';
        this.promoStatusMsgEl.style.color = '#ef4444';
        this.promoStatusMsgEl.textContent = '✕ Etibarsız promo kod. BLACKFRIDAY kodunu yoxlayın.';
      }
      toast.error('Etibarsız promo kod.');
    }

    this.recalculateTotalWithAncillaries();
  }

  /**
   * Converts an amount in AZN to integer qəpik (cents) to avoid floating-point errors.
   */
  toCents(amount) {
    return Math.round((Number(amount) || 0) * 100);
  }

  /**
   * Applies the promo discount to a single passenger amount (in cents).
   * Mirrors the backend exactly: Math.Round(amount * (1 - pct), 2, MidpointRounding.AwayFromZero).
   * Integer arithmetic keeps x.xx5 midpoints exact, so JS and C# always agree.
   */
  applyDiscountCents(cents) {
    if (!this.discountPercentage) return cents;
    return Math.round((cents * (100 - this.discountPercentage)) / 100);
  }

  recalculateTotalWithAncillaries() {
    let subTotalCents = 0;
    let finalTotalCents = 0;

    const passengerCards = document.querySelectorAll('.passenger-card');
    if (passengerCards.length > 0) {
      // Per-passenger calculation (seat price + baggage + meal), discounted and rounded per passenger like the backend
      passengerCards.forEach((card) => {
        const seatId = parseInt(card.dataset.seatId, 10);
        const seat = this.heldSeatsList.find((s) => s.seatId === seatId);
        let passengerCents = this.toCents(seat ? seat.price : 0);

        card.querySelectorAll('.p-ancillary-select').forEach((sel) => {
          passengerCents += this.toCents(sel.selectedOptions[0]?.getAttribute('data-price') || '0');
        });

        subTotalCents += passengerCents;
        finalTotalCents += this.applyDiscountCents(passengerCents);
      });
    } else {
      // Forms not rendered yet: seat prices only
      this.heldSeatsList.forEach((s) => {
        const seatCents = this.toCents(s.price);
        subTotalCents += seatCents;
        finalTotalCents += this.applyDiscountCents(seatCents);
      });
    }

    const subTotal = subTotalCents / 100;
    this.expectedTotalAmount = finalTotalCents / 100;

    if (this.summaryTotalAmountEl) {
      if (this.discountPercentage > 0) {
        this.summaryTotalAmountEl.innerHTML = `
          <span style="text-decoration: line-through; opacity: 0.6; font-size: 0.8em; margin-right: 6px;">${subTotal.toFixed(2)} ₼</span>
          <span style="color: #10b981; font-weight: 700;">${this.expectedTotalAmount.toFixed(2)} ₼</span>
        `;
      } else {
        this.summaryTotalAmountEl.textContent = `${this.expectedTotalAmount.toFixed(2)} ₼`;
      }
    }

    if (this.btnPayEl) {
      this.btnPayEl.textContent = `Ödənişi Tamamla (${this.expectedTotalAmount.toFixed(2)} ₼)`;
    }
  }

  prefillContactInfo() {
    const user = auth.getUser();
    if (user) {
      if (this.contactEmailEl && !this.contactEmailEl.value) {
        this.contactEmailEl.value = user.email || '';
      }
      if (this.cardHolderEl && !this.cardHolderEl.value && user.firstName && user.lastName) {
        this.cardHolderEl.value = `${user.firstName} ${user.lastName}`.toUpperCase();
      }
    }
  }

  startHoldCountdown(remainingSeconds, expiresAtUtc) {
    this.clearHoldTimer();

    const targetTime = expiresAtUtc
      ? new Date(expiresAtUtc).getTime()
      : Date.now() + remainingSeconds * 1000;

    const updateTimer = () => {
      const now = Date.now();
      const diffSeconds = Math.max(0, Math.floor((targetTime - now) / 1000));

      const minutes = Math.floor(diffSeconds / 60);
      const seconds = diffSeconds % 60;
      const formatted = `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;

      if (this.checkoutTimerEl) {
        this.checkoutTimerEl.textContent = formatted;
      }

      if (diffSeconds <= 0) {
        this.clearHoldTimer();
        toast.warning('Rezervasiya müddəti (10 dəqiqə) bitdi. Zəhmət olmasa yerləri yenidən seçin.');
        this.showFatalError(
          'Rezervasiya müddəti bitdi. Oturacaqlar azad edildi. Zəhmət olmasa xəritədən yenidən yer seçin.',
          `seatmap.html?flightId=${this.flightId}&passengers=${this.passengersCount}`,
          'Oturacaq seçiminə qayıt'
        );
      }
    };

    updateTimer();
    this.holdTimerInterval = setInterval(updateTimer, 1000);
  }

  clearHoldTimer() {
    if (this.holdTimerInterval) {
      clearInterval(this.holdTimerInterval);
      this.holdTimerInterval = null;
    }
  }

  checkDuplicatePassportsLive() {
    const seen = new Set();
    const dupMsg = i18n.t('checkout.duplicatePassportError');
    let hasDuplicate = false;

    this.heldSeatsList.forEach((seat) => {
      const passInput = document.getElementById(`p_passport_${seat.seatId}`);
      const passError = document.getElementById(`p_passport_error_${seat.seatId}`);
      const normalized = normalizePassport(passInput?.value || '');

      if (!normalized) {
        if (passError && passError.textContent === dupMsg) {
          this.clearFieldError(passInput, passError);
        }
        return;
      }

      if (seen.has(normalized)) {
        hasDuplicate = true;
        this.setFieldError(passInput, passError, dupMsg);
      } else {
        seen.add(normalized);
        if (passError && passError.textContent === dupMsg) {
          this.clearFieldError(passInput, passError);
        }
      }
    });

    return hasDuplicate;
  }

  validatePassengerForms() {
    let isValid = true;
    const seenPassports = new Set();
    const dupMsg = i18n.t('checkout.duplicatePassportError');
    let hasDuplicatePassport = false;

    this.heldSeatsList.forEach((seat) => {
      const fnInput = document.getElementById(`p_first_name_${seat.seatId}`);
      const fnError = document.getElementById(`p_first_name_error_${seat.seatId}`);
      const lnInput = document.getElementById(`p_last_name_${seat.seatId}`);
      const lnError = document.getElementById(`p_last_name_error_${seat.seatId}`);
      const passInput = document.getElementById(`p_passport_${seat.seatId}`);
      const passError = document.getElementById(`p_passport_error_${seat.seatId}`);
      const dobInput = document.getElementById(`p_dob_${seat.seatId}`);
      const dobError = document.getElementById(`p_dob_error_${seat.seatId}`);

      // First Name
      const fnRes = validateName(fnInput?.value || '', i18n.t('validation.labelFirstName'));
      if (!fnRes.isValid) {
        isValid = false;
        this.setFieldError(fnInput, fnError, fnRes.error);
      } else {
        this.clearFieldError(fnInput, fnError);
      }

      // Last Name
      const lnRes = validateName(lnInput?.value || '', i18n.t('validation.labelLastName'));
      if (!lnRes.isValid) {
        isValid = false;
        this.setFieldError(lnInput, lnError, lnRes.error);
      } else {
        this.clearFieldError(lnInput, lnError);
      }

      // Passport (format + duplicate check across passengers in same booking)
      const passRes = validatePassport(passInput?.value || '');
      if (!passRes.isValid) {
        isValid = false;
        this.setFieldError(passInput, passError, passRes.error);
      } else {
        const normalizedPass = normalizePassport(passInput?.value || '');
        if (seenPassports.has(normalizedPass)) {
          isValid = false;
          hasDuplicatePassport = true;
          this.setFieldError(passInput, passError, dupMsg);
        } else {
          seenPassports.add(normalizedPass);
          this.clearFieldError(passInput, passError);
        }
      }

      // DOB
      const dobRes = validateDateOfBirth(dobInput?.value || '');
      if (!dobRes.isValid) {
        isValid = false;
        this.setFieldError(dobInput, dobError, dobRes.error);
      } else {
        this.clearFieldError(dobInput, dobError);
      }
    });

    // Contact Email
    const emailRes = validateEmail(this.contactEmailEl?.value || '');
    if (!emailRes.isValid) {
      isValid = false;
      this.setFieldError(this.contactEmailEl, this.contactEmailErrorEl, emailRes.error);
    } else {
      this.clearFieldError(this.contactEmailEl, this.contactEmailErrorEl);
    }

    // Contact Phone
    const phoneRes = validatePhone(this.contactPhoneEl?.value || '');
    if (!phoneRes.isValid) {
      isValid = false;
      this.setFieldError(this.contactPhoneEl, this.contactPhoneErrorEl, phoneRes.error);
    } else {
      this.clearFieldError(this.contactPhoneEl, this.contactPhoneErrorEl);
    }

    this.hasDuplicatePassport = hasDuplicatePassport;
    return isValid;
  }

  validatePaymentForm() {
    let isValid = true;

    // Cardholder Name
    const holderRes = validateName(this.cardHolderEl?.value || '', i18n.t('validation.labelCardHolder'));
    if (!holderRes.isValid) {
      isValid = false;
      this.setFieldError(this.cardHolderEl, this.cardHolderErrorEl, holderRes.error);
    } else {
      this.clearFieldError(this.cardHolderEl, this.cardHolderErrorEl);
    }

    // Card Number (Luhn)
    const numberRes = validateCardNumber(this.cardNumberEl?.value || '');
    if (!numberRes.isValid) {
      isValid = false;
      this.setFieldError(this.cardNumberEl, this.cardNumberErrorEl, numberRes.error);
    } else {
      this.clearFieldError(this.cardNumberEl, this.cardNumberErrorEl);
    }

    // Expiry Date (MM/YY)
    const expiryRes = validateCardExpiry(this.cardExpiryEl?.value || '');
    if (!expiryRes.isValid) {
      isValid = false;
      this.setFieldError(this.cardExpiryEl, this.cardExpiryErrorEl, expiryRes.error);
    } else {
      this.clearFieldError(this.cardExpiryEl, this.cardExpiryErrorEl);
    }

    // CVV
    const cvvRes = validateCvv(this.cardCvvEl?.value || '');
    if (!cvvRes.isValid) {
      isValid = false;
      this.setFieldError(this.cardCvvEl, this.cardCvvErrorEl, cvvRes.error);
    } else {
      this.clearFieldError(this.cardCvvEl, this.cardCvvErrorEl);
    }

    return isValid;
  }

  async handleCheckoutSubmit() {
    if (this.isSubmitting) return;

    if (auth.isAdmin()) {
      toast.warning(auth.ADMIN_BOOKING_RESTRICTION_MSG, 'Admin Məhdudiyyəti');
      return;
    }

    // 1. Validate Passenger Forms
    const isPassengersValid = this.validatePassengerForms();
    // 2. Validate Payment Form
    const isPaymentValid = this.validatePaymentForm();

    if (!isPassengersValid || !isPaymentValid) {
      if (this.hasDuplicatePassport) {
        toast.warning(i18n.t('checkout.duplicatePassportError'));
      } else {
        toast.warning('Zəhmət olmasa formadakı bütün qırmızı xətaları düzəldin.');
      }
      return;
    }

    this.isSubmitting = true;
    this.setButtonBusy(this.btnPayEl, true, 'Ödəniş icra olunur...');

    try {
      const passengers = this.heldSeatsList.map((seat) => {
        const fn = document.getElementById(`p_first_name_${seat.seatId}`)?.value.trim() || '';
        const ln = document.getElementById(`p_last_name_${seat.seatId}`)?.value.trim() || '';
        const pass = normalizePassport(document.getElementById(`p_passport_${seat.seatId}`)?.value || '');
        const dob = document.getElementById(`p_dob_${seat.seatId}`)?.value || '';
        const gender = document.getElementById(`p_gender_${seat.seatId}`)?.value || 'Male';
        const baggage = document.getElementById(`p_baggage_${seat.seatId}`)?.value || 'Standard';
        const meal = document.getElementById(`p_meal_${seat.seatId}`)?.value || 'Standard';

        return {
          seatId: seat.seatId,
          firstName: fn,
          lastName: ln,
          passportNumber: pass,
          dateOfBirth: new Date(dob + 'T00:00:00Z').toISOString(),
          gender: gender,
          baggageOption: baggage,
          mealOption: meal,
          email: this.contactEmailEl?.value.trim() || '',
          phoneNumber: this.contactPhoneEl?.value.trim() || ''
        };
      });

      const payload = {
        flightId: this.flightId,
        expectedTotalAmount: this.expectedTotalAmount,
        promoCode: this.appliedPromoCode,
        passengers: passengers,
        contact: {
          email: this.contactEmailEl?.value.trim() || '',
          phoneNumber: this.contactPhoneEl?.value.trim() || ''
        },
        card: {
          cardNumber: (this.cardNumberEl?.value || '').replace(/\s/g, ''),
          cardHolderName: (this.cardHolderEl?.value || '').trim(),
          expiryMonthYear: (this.cardExpiryEl?.value || '').trim(),
          cvv: (this.cardCvvEl?.value || '').trim()
        }
      };

      const result = await http.post(API_CONFIG.ENDPOINTS.CHECKOUT, payload);

      toast.success(`Ödəniş uğurla tamamlandı! Rezervasiya nömrəniz: ${result.pnrCode}`);
      this.clearHoldTimer();

      // Store latest booking details in sessionStorage for confirmation page display
      try {
        sessionStorage.setItem('skyreserve_latest_booking', JSON.stringify({
          pnrCode: result.pnrCode,
          bookingId: result.bookingId,
          status: result.status,
          flightId: this.flightId,
          flight: this.flight,
          heldSeats: this.heldSeatsList,
          totalAmount: result.totalAmount || this.expectedTotalAmount,
          passengers: passengers,
          contact: payload.contact,
          createdAtUtc: result.createdAtUtc || new Date().toISOString()
        }));
      } catch (storageErr) {
        console.debug('Session storage failed:', storageErr);
      }

      // Redirect to confirmation page
      window.location.href = `confirmation.html?pnr=${encodeURIComponent(result.pnrCode)}`;
    } catch (err) {
      console.error('Checkout failed:', err);
      const status = err.statusCode ?? err.status;

      const isPriceChanged = typeof err.message === 'string' && err.message.startsWith('PriceChanged');

      if (status === 409 && isPriceChanged) {
        // Keep everything the user typed; only the seat prices and the total are refreshed
        const newTotal = await this.refreshSeatPrices();
        if (newTotal === null) {
          this.showPaymentError('Uçuşun bilet qiyməti dəyişdi, lakin yeni qiymət yüklənmədi. Zəhmət olmasa səhifəni yeniləyin.', 'Qiymət Dəyişikliyi');
        } else {
          toast.error(`Bilet qiyməti dəyişdi. Yeni məbləğ: ${newTotal.toFixed(2)} ₼`);
          this.showPaymentError(
            `Uçuşun bilet qiyməti dəyişdi. Yeni məbləğ: ${newTotal.toFixed(2)} ₼. Məlumatlarınız saxlanılıb, məbləği yoxlayıb ödənişi yenidən təsdiqləyin.`,
            'Qiymət Dəyişikliyi'
          );
        }
      } else if (status === 409) {
        toast.error(err.message || 'Rezervasiyanın vaxtı bitib və ya qiymət dəyişib.');
        if (err.message && (err.message.toLowerCase().includes('hold') || err.message.toLowerCase().includes('expired'))) {
          this.showFatalError(
            'Oturacaq rezervasiyasının 10 dəqiqəlik vaxtı bitdi. Zəhmət olmasa xəritədən yenidən yer seçin.',
            `seatmap.html?flightId=${this.flightId}&passengers=${this.passengersCount}`,
            'Oturacaq seçiminə qayıt'
          );
        } else {
          this.showPaymentError(err.message || 'Münaqişə baş verdi. Zəhmət olmasa təkrar cəhd edin.', i18n.t('checkout.conflictTitle'));
        }
      } else if (status === 400) {
        const detailedError = Array.isArray(err.errors) && err.errors.length > 0
          ? err.errors.join(' ')
          : (err.message || 'Daxil edilən məlumatlarda xəta var.');
        toast.error(detailedError);
        this.showPaymentError(detailedError, i18n.t('checkout.validationTitle'));
      } else if (status === 502) {
        toast.error('Ödəniş şlüzü ilə əlaqə kəsildi (502 Bad Gateway). Zəhmət olmasa bir az sonra yenidən cəhd edin. Yerləriniz rezervdə qalır.');
        this.showPaymentError('Ödəniş şlüzü ilə əlaqə kəsildi (502 Bad Gateway). Yerləriniz rezervdə saxlanılır, bir az sonra yenidən cəhd edin.', 'Şlüz Xətası (502)');
      } else {
        toast.error(err.message || 'Ödəniş bank tərəfindən rədd edildi.');
        this.showPaymentError(
          err.message || 'Ödəniş bank tərəfindən rədd edildi. Zəhmət olmasa kart məlumatlarınızı yoxlayın və ya başqa kartla cəhd edin. Yerləriniz rezervdə saxlanılır.',
          'Ödəniş Rədd Edildi'
        );
      }
    } finally {
      this.isSubmitting = false;
      this.setButtonBusy(this.btnPayEl, false, `Ödənişi Tamamla (${this.expectedTotalAmount.toFixed(2)} ₼)`);
    }
  }

  showPaymentError(message, title = 'Ödəniş rədd edildi') {
    if (this.paymentErrorBannerEl) {
      if (this.paymentErrorTitleEl) this.paymentErrorTitleEl.textContent = title;
      if (this.paymentErrorMessageEl) this.paymentErrorMessageEl.textContent = message;
      this.paymentErrorBannerEl.classList.remove('hidden');
      this.paymentErrorBannerEl.style.display = 'flex';
      this.paymentErrorBannerEl.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }
  }

  clearPaymentError() {
    if (this.paymentErrorBannerEl) {
      this.paymentErrorBannerEl.classList.add('hidden');
      this.paymentErrorBannerEl.style.display = 'none';
    }
  }

  setButtonBusy(btn, isBusy, text = null) {
    if (!btn) return;
    btn.disabled = isBusy;
    if (text) {
      btn.textContent = text;
    }
  }

  setFieldError(inputEl, errorEl, message) {
    if (inputEl) inputEl.classList.add('is-invalid');
    if (errorEl) {
      errorEl.textContent = message || '';
      errorEl.style.display = message ? 'block' : 'none';
    }
  }

  clearFieldError(inputEl, errorEl) {
    if (inputEl) inputEl.classList.remove('is-invalid');
    if (errorEl) {
      errorEl.textContent = '';
      errorEl.style.display = 'none';
    }
  }

  setLoading(isLoading) {
    if (this.loadingEl) {
      this.loadingEl.classList.toggle('hidden', !isLoading);
      this.loadingEl.style.display = isLoading ? 'block' : 'none';
    }
    if (this.mainContentEl) {
      this.mainContentEl.classList.toggle('hidden', isLoading);
      this.mainContentEl.style.display = isLoading ? 'none' : 'grid';
    }
    if (this.errorEl) {
      this.errorEl.classList.add('hidden');
      this.errorEl.style.display = 'none';
    }
  }

  showFatalError(message, actionUrl, actionText) {
    if (this.loadingEl) this.loadingEl.style.display = 'none';
    if (this.mainContentEl) this.mainContentEl.style.display = 'none';
    if (this.holdTimerBannerEl) this.holdTimerBannerEl.style.display = 'none';

    if (this.errorEl) {
      this.errorEl.classList.remove('hidden');
      this.errorEl.style.display = 'block';
      if (this.errorTextEl) this.errorTextEl.textContent = message;
      if (this.btnErrorActionEl) {
        this.btnErrorActionEl.href = actionUrl;
        this.btnErrorActionEl.textContent = actionText;
      }
    }
  }

  formatDateTime(date, timeZone = 'Asia/Baku') {
    return formatDateTimeInTimeZone(date, timeZone, i18n.getLanguage());
  }

  escapeHtml(str) {
    if (!str) return '';
    return String(str)
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#39;');
  }
}

document.addEventListener('DOMContentLoaded', () => {
  new CheckoutApp();
});
