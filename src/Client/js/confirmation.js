/**
 * SkyReserve - Booking Confirmation Controller (F6)
 * Renders confirmed booking itinerary, PNR, passengers, seats, payment receipt, and print view.
 * Conforms to taste-skill guidelines: clean, accessible, pure vanilla ES6+.
 */

import { initNavbar } from './components/navbar.js';
import { toast } from './components/toast.js';
import { http, downloadFile } from './api/http.js';
import { API_CONFIG } from './api/config.js';
import { auth } from './auth.js';
import { speechService } from './utils/speechSynthesis.js';
import { i18n } from './utils/i18n.js';
import {
  parseUtcDate,
  formatTimeInTimeZone,
  formatDateInTimeZone,
  formatDateTimeInTimeZone,
  getTimeZoneNote
} from './utils/timezone.js';
import { getBaggageLabel, getMealLabel } from './utils/ticketOptions.js';

/**
 * Booking status (backend BookingStatus enum name) -> badge label, badge colour modifier and voice intro.
 */
const BOOKING_STATUS_VIEW = {
  Confirmed: { labelKey: 'confirm.statusConfirmed', modifier: '', voiceKey: 'confirm.voiceIntroConfirmed', titleKey: 'confirm.heroTitle', subtitleKey: 'confirm.heroSubtitle', icon: '✓' },
  Pending: { labelKey: 'confirm.statusPending', modifier: 'is-pending', voiceKey: 'confirm.voiceIntroPending', titleKey: 'confirm.heroTitlePending', subtitleKey: 'confirm.heroSubtitlePending', icon: '⏳' },
  Cancelled: { labelKey: 'confirm.statusCancelled', modifier: 'is-cancelled', voiceKey: 'confirm.voiceIntroCancelled', titleKey: 'confirm.heroTitleCancelled', subtitleKey: 'confirm.heroSubtitleCancelled', icon: '✕' },
  Expired: { labelKey: 'confirm.statusExpired', modifier: 'is-cancelled', voiceKey: 'confirm.voiceIntroExpired', titleKey: 'confirm.heroTitleExpired', subtitleKey: 'confirm.heroSubtitleExpired', icon: '⌛' },
  Completed: { labelKey: 'confirm.statusCompleted', modifier: 'is-completed', voiceKey: 'confirm.voiceIntroCompleted', titleKey: 'confirm.heroTitleCompleted', subtitleKey: 'confirm.heroSubtitleCompleted', icon: '✓' }
};

class ConfirmationApp {
  constructor() {
    this.pnrCode = '';
    this.bookingData = null;

    // Elements
    this.loadingEl = document.getElementById('loading-indicator');
    this.bookingContentEl = document.getElementById('booking-content');
    this.pnrLookupFallbackEl = document.getElementById('pnr-lookup-fallback');
    this.pnrLookupFormEl = document.getElementById('pnr-lookup-form');
    this.lookupLastNameEl = document.getElementById('lookup-last-name');
    this.lookupErrorEl = document.getElementById('lookup-error');

    // PNR Display
    this.pnrCodeDisplayEl = document.getElementById('pnr-code-display');
    this.btnCopyPnrEl = document.getElementById('btn-copy-pnr');
    this.btnSpeakPnrEl = document.getElementById('btn-speak-pnr');
    this.copyTextEl = document.getElementById('copy-text');
    this.pnrStatusBadgeEl = document.getElementById('pnr-status-badge');
    this.heroTitleEl = document.querySelector('.confirmation-title');
    this.heroIconEl = document.querySelector('.success-badge-circle');
    this.heroSubtitleEl = document.querySelector('.confirmation-subtitle');
    this.pnrCreatedDateEl = document.getElementById('pnr-created-date');

    // Itinerary
    this.itineraryAirlineEl = document.getElementById('itinerary-airline');
    this.itineraryFlightNumberEl = document.getElementById('itinerary-flight-number');
    this.itineraryAircraftEl = document.getElementById('itinerary-aircraft');

    this.itineraryDepTimeEl = document.getElementById('itinerary-dep-time');
    this.itineraryDepTzEl = document.getElementById('itinerary-dep-tz');
    this.itineraryDepCodeEl = document.getElementById('itinerary-dep-code');
    this.itineraryDepCityEl = document.getElementById('itinerary-dep-city');
    this.itineraryDepDateEl = document.getElementById('itinerary-dep-date');

    this.itineraryDurationEl = document.getElementById('itinerary-duration');

    this.itineraryArrTimeEl = document.getElementById('itinerary-arr-time');
    this.itineraryArrTzEl = document.getElementById('itinerary-arr-tz');
    this.itineraryArrCodeEl = document.getElementById('itinerary-arr-code');
    this.itineraryArrCityEl = document.getElementById('itinerary-arr-city');
    this.itineraryArrDateEl = document.getElementById('itinerary-arr-date');

    // Passengers & Seats
    this.passengersTableBodyEl = document.getElementById('passengers-table-body');

    // Payment & Contact
    this.paymentStatusDisplayEl = document.getElementById('payment-status-display');
    this.paymentMethodDisplayEl = document.getElementById('payment-method-display');
    this.paymentRefDisplayEl = document.getElementById('payment-ref-display');
    this.paymentTotalDisplayEl = document.getElementById('payment-total-display');
    this.contactEmailDisplayEl = document.getElementById('contact-email-display');
    this.contactPhoneDisplayEl = document.getElementById('contact-phone-display');

    // Print & Download Buttons
    this.btnPrintTicketEl = document.getElementById('btn-print-ticket');
    this.btnDownloadBoardingPassEl = document.getElementById('btn-download-boarding-pass');
    this.boardingPassHeaderEl = document.getElementById('passengers-boarding-pass-header');
  }

  async init() {
    initNavbar('#navbar-container');
    i18n.init();
    window.addEventListener('languagechange', () => {
      // setLanguage has already applied data-i18n; texts built from booking data are redrawn here (without reading the PNR aloud again)
      if (this.bookingData) this.renderBooking({ speak: false });
    });

    const params = new URLSearchParams(window.location.search);
    this.pnrCode = (params.get('pnr') || '').trim().toUpperCase();

    if (!this.pnrCode) {
      toast.error(i18n.t('confirm.pnrNotFound'));
      setTimeout(() => {
        window.location.href = 'index.html';
      }, 2000);
      return;
    }

    this.bindEvents();
    await this.loadBookingData();
  }

  bindEvents() {
    // Copy PNR handler
    if (this.btnCopyPnrEl) {
      this.btnCopyPnrEl.addEventListener('click', () => this.copyPnrToClipboard());
    }

    // Speak PNR handler
    if (this.btnSpeakPnrEl) {
      this.btnSpeakPnrEl.addEventListener('click', () => {
        if (this.pnrCode) {
          speechService.speakSpellOut(this.pnrCode, { force: true });
          toast.info(i18n.tf('confirm.speakingToast', { code: this.pnrCode.split('').join(' ') }), i18n.t('flights.voiceAssistantTitle'));
        }
      });
    }

    // Print handler
    if (this.btnPrintTicketEl) {
      this.btnPrintTicketEl.addEventListener('click', () => {
        window.print();
      });
    }

    // Boarding Pass Download handler
    if (this.btnDownloadBoardingPassEl) {
      this.btnDownloadBoardingPassEl.addEventListener('click', () => {
        if (this.bookingData && this.bookingData.id) {
          this.downloadBoardingPass(this.bookingData.id, this.btnDownloadBoardingPassEl);
        } else {
          toast.error(i18n.t('confirm.dataIncomplete'));
        }
      });
    }

    // Ticket Boarding Pass delegation
    if (this.passengersTableBodyEl) {
      this.passengersTableBodyEl.addEventListener('click', (e) => {
        const tBtn = e.target.closest('.btn-ticket-boarding-pass');
        if (tBtn && this.bookingData && this.bookingData.id) {
          const ticketId = tBtn.getAttribute('data-ticket-id');
          this.downloadBoardingPass(this.bookingData.id, tBtn, ticketId);
        }
      });
    }

    // Fallback lookup form handler
    if (this.pnrLookupFormEl) {
      this.pnrLookupFormEl.addEventListener('submit', async (e) => {
        e.preventDefault();
        await this.handleManualLookup();
      });
    }
  }

  async loadBookingData() {
    this.showLoading(true);

    try {
      // 1. Check if user is authenticated and fetch from MY_BOOKINGS
      if (auth.isAuthenticated()) {
        try {
          const myBookingsResponse = await http.get(`${API_CONFIG.ENDPOINTS.MY_BOOKINGS}?pageSize=50`);
          if (myBookingsResponse && myBookingsResponse.items && myBookingsResponse.items.length > 0) {
            const matched = myBookingsResponse.items.find(
              (b) => (b.pnrCode || '').toUpperCase() === this.pnrCode
            );
            if (matched) {
              this.bookingData = matched;
              this.renderBooking();
              this.showLoading(false);
              return;
            }
          }
        } catch (myErr) {
          console.warn('Could not fetch user bookings via /my:', myErr);
        }
      }

      // 2. Check sessionStorage for latest booking
      let sessionData = null;
      try {
        const raw = sessionStorage.getItem('skyreserve_latest_booking');
        if (raw) {
          const parsed = JSON.parse(raw);
          if ((parsed.pnrCode || '').toUpperCase() === this.pnrCode) {
            sessionData = parsed;
          }
        }
      } catch (e) {
        console.warn('Could not parse sessionStorage booking:', e);
      }

      // 3. If we have passenger last name from sessionData, query GET BOOKING_BY_PNR
      if (sessionData && sessionData.passengers && sessionData.passengers.length > 0) {
        const lastName = sessionData.passengers[0].lastName;
        try {
          const pnrLookupResponse = await http.get(
            `${API_CONFIG.ENDPOINTS.BOOKING_BY_PNR}/${encodeURIComponent(this.pnrCode)}?lastName=${encodeURIComponent(lastName)}`
          );
          if (pnrLookupResponse) {
            this.bookingData = pnrLookupResponse;
            this.renderBooking();
            this.showLoading(false);
            return;
          }
        } catch (pnrErr) {
          console.warn('Could not fetch booking by PNR query:', pnrErr);
        }

        // Fallback: render from sessionStorage cached object directly
        this.renderFromSessionData(sessionData);
        this.showLoading(false);
        return;
      }

      // 4. If neither authenticated nor sessionStorage has the passenger last name, show manual lookup prompt
      this.showLoading(false);
      this.showLookupFallback(true);
    } catch (err) {
      console.error('Fatal error loading confirmation booking:', err);
      this.showLoading(false);
      this.showLookupFallback(true);
    }
  }

  async handleManualLookup() {
    if (!this.lookupLastNameEl) return;
    const lastName = this.lookupLastNameEl.value.trim();

    if (!lastName) {
      this.showLookupError(i18n.t('confirm.lookupEmpty'));
      return;
    }

    this.showLookupError(null);
    const submitBtn = document.getElementById('btn-lookup-submit');
    if (submitBtn) {
      submitBtn.disabled = true;
      submitBtn.textContent = i18n.t('confirm.lookupChecking');
    }

    try {
      const response = await http.get(
        `${API_CONFIG.ENDPOINTS.BOOKING_BY_PNR}/${encodeURIComponent(this.pnrCode)}?lastName=${encodeURIComponent(lastName)}`
      );

      if (response) {
        this.bookingData = response;
        this.showLookupFallback(false);
        this.renderBooking();
        toast.success(i18n.t('confirm.lookupFound'));
      } else {
        this.showLookupError(i18n.t('confirm.lookupNotFound'));
      }
    } catch (err) {
      console.error('Lookup failed:', err);
      this.showLookupError(err.message || i18n.t('confirm.lookupMismatch'));
    } finally {
      if (submitBtn) {
        submitBtn.disabled = false;
        submitBtn.textContent = i18n.t('confirm.lookupSubmit');
      }
    }
  }

  /**
   * @param {{speak?: boolean}} [options] speak: false on a language switch, so the PNR is not read out again
   */
  renderBooking({ speak = true } = {}) {
    if (!this.bookingData) return;

    const b = this.bookingData;

    // 1. PNR Details
    if (this.pnrCodeDisplayEl) this.pnrCodeDisplayEl.textContent = b.pnrCode;

    // Automatically spell out PNR if voice assistant is active; the intro follows the booking status
    if (speak && speechService.isEnabled() && b.pnrCode) {
      const status = BOOKING_STATUS_VIEW[b.status];
      const isEnglish = i18n.getLanguage() === 'en';
      speechService.speakSpellOut(b.pnrCode, {
        intro: i18n.t(status ? status.voiceKey : 'confirm.voiceIntroDefault'),
        lang: isEnglish ? 'en-US' : 'az-AZ'
      });
    }

    const createdDate = parseUtcDate(b.createdAtUtc);
    if (this.pnrCreatedDateEl) {
      this.pnrCreatedDateEl.textContent = createdDate ? i18n.tf('confirm.orderDate', { date: this.formatDateTime(createdDate) }) : '';
    }

    // 2. Flight / Itinerary
    if (this.itineraryAirlineEl) this.itineraryAirlineEl.textContent = b.airlineName || 'SkyReserve Airlines';
    if (this.itineraryFlightNumberEl) this.itineraryFlightNumberEl.textContent = b.flightNumber || '---';
    if (this.itineraryAircraftEl) this.itineraryAircraftEl.textContent = b.aircraftModel ? i18n.tf('confirm.aircraft', { model: b.aircraftModel }) : '';

    const depDate = parseUtcDate(b.departureTimeUtc);
    const arrDate = parseUtcDate(b.arrivalTimeUtc);
    const lang = i18n.getLanguage();

    if (depDate) {
      if (this.itineraryDepTimeEl) this.itineraryDepTimeEl.textContent = formatTimeInTimeZone(depDate, b.departureTimeZone);
      if (this.itineraryDepTzEl) this.itineraryDepTzEl.textContent = getTimeZoneNote(b.departureTimeZone, lang);
      if (this.itineraryDepCodeEl) this.itineraryDepCodeEl.textContent = b.departureAirportCode;
      if (this.itineraryDepCityEl) this.itineraryDepCityEl.textContent = `${b.departureCity || ''} (${b.departureAirportName || ''})`;
      if (this.itineraryDepDateEl) this.itineraryDepDateEl.textContent = formatDateInTimeZone(depDate, b.departureTimeZone, lang);
    }

    if (arrDate) {
      if (this.itineraryArrTimeEl) this.itineraryArrTimeEl.textContent = formatTimeInTimeZone(arrDate, b.arrivalTimeZone);
      if (this.itineraryArrTzEl) this.itineraryArrTzEl.textContent = getTimeZoneNote(b.arrivalTimeZone, lang);
      if (this.itineraryArrCodeEl) this.itineraryArrCodeEl.textContent = b.arrivalAirportCode;
      if (this.itineraryArrCityEl) this.itineraryArrCityEl.textContent = `${b.arrivalCity || ''} (${b.arrivalAirportName || ''})`;
      if (this.itineraryArrDateEl) this.itineraryArrDateEl.textContent = formatDateInTimeZone(arrDate, b.arrivalTimeZone, lang);
    }

    if (depDate && arrDate && this.itineraryDurationEl) {
      const diffMs = arrDate - depDate;
      const totalMinutes = Math.max(0, Math.floor(diffMs / (1000 * 60)));
      const hours = Math.floor(totalMinutes / 60);
      const minutes = totalMinutes % 60;
      this.itineraryDurationEl.textContent = i18n.tf('confirm.duration', { h: hours, m: minutes });
    }

    // Ticket actions follow the backend rules: boarding passes only for Confirmed bookings and a signed-in
    // owner (otherwise the API answers 400 / 401); printing only for Confirmed or Completed bookings
    const canDownloadBoardingPass = b.status === 'Confirmed' && auth.isAuthenticated();
    const canPrintTicket = b.status === 'Confirmed' || b.status === 'Completed';

    if (this.btnDownloadBoardingPassEl) this.btnDownloadBoardingPassEl.classList.toggle('hidden', !canDownloadBoardingPass);
    if (this.btnPrintTicketEl) this.btnPrintTicketEl.classList.toggle('hidden', !canPrintTicket);
    if (this.boardingPassHeaderEl) this.boardingPassHeaderEl.classList.toggle('hidden', !canDownloadBoardingPass);

    // 3. Passengers & Seats Table
    if (this.passengersTableBodyEl) {
      this.passengersTableBodyEl.innerHTML = '';

      const tickets = b.tickets || [];
      tickets.forEach((ticket, idx) => {
        const tr = document.createElement('tr');
        const classLabel = ticket.seatClass === 'Business' ? i18n.t('seatmap.classBusiness')
          : ticket.seatClass === 'Economy' ? i18n.t('seatmap.classEconomy') : '---';
        const priceStr = ticket.price == null ? '—' : `${Number(ticket.price).toFixed(2)} AZN`;

        tr.innerHTML = `
          <td><strong>${idx + 1}</strong></td>
          <td>
            <strong>${this.escapeHtml(ticket.passengerFirstName)} ${this.escapeHtml(ticket.passengerLastName)}</strong>
            <div style="font-size: 11.5px; color: var(--color-text-muted); margin-top: 3px;">
              <span>🧳 ${this.escapeHtml(getBaggageLabel(ticket.baggageOption))}</span> • 
              <span>🍽️ ${this.escapeHtml(getMealLabel(ticket.mealOption))}</span>
            </div>
          </td>
          <td>${this.escapeHtml(ticket.passportNumber)}</td>
          <td>
            <span class="seat-pill">${this.escapeHtml(ticket.seatNumber)}</span>
          </td>
          <td>${this.escapeHtml(classLabel)}</td>
          <td style="font-family: var(--font-mono, monospace); font-size: var(--text-xs); color: var(--color-text-muted);">
            ${this.escapeHtml(ticket.ticketNumber || '—')}
          </td>
          <td style="text-align: right; font-weight: var(--font-weight-bold);">
            ${priceStr}
          </td>
          ${canDownloadBoardingPass ? `<td style="text-align: center;">${ticket.isCancelled || !ticket.ticketId
            ? '<span style="color: var(--color-text-muted);">—</span>'
            : `<button type="button" class="btn btn-ghost btn-sm btn-ticket-boarding-pass" data-ticket-id="${ticket.ticketId}" title="Boarding Pass (PDF)">
              🎫 PDF
            </button>`}</td>` : ''}
        `;
        this.passengersTableBodyEl.appendChild(tr);
      });
    }

    // 4. Payment & Contact Summary
    this.renderStatusBadges(b);

    if (this.paymentMethodDisplayEl) {
      // Backend stores the method as a code ("CreditCard"); unknown values are shown as they are
      const method = b.payment?.paymentMethod;
      this.paymentMethodDisplayEl.textContent = !method || method === 'CreditCard'
        ? i18n.t('confirm.paymentMethodCard')
        : method;
    }

    if (this.paymentRefDisplayEl) {
      const ref = b.payment?.transactionReference || '—';
      this.paymentRefDisplayEl.textContent = ref;
    }

    if (this.paymentTotalDisplayEl) {
      const total = Number(b.totalAmount || 0).toFixed(2);
      this.paymentTotalDisplayEl.textContent = `${total} AZN`;
    }

    if (this.contactEmailDisplayEl) {
      this.contactEmailDisplayEl.textContent = b.contactEmail || '---';
    }

    if (this.contactPhoneDisplayEl) {
      this.contactPhoneDisplayEl.textContent = b.contactPhone || '---';
    }

    // Show content
    if (this.bookingContentEl) {
      this.bookingContentEl.classList.remove('hidden');
    }
  }

  /**
   * Fills the status badges from booking data in the current language.
   */
  renderStatusBadges(b) {
    const status = BOOKING_STATUS_VIEW[b.status];

    // Hero title and subtitle follow the status; data-i18n is switched too so applyTranslations keeps the right text
    if (this.heroTitleEl) {
      const titleKey = status ? status.titleKey : 'confirm.heroTitleDefault';
      this.heroTitleEl.setAttribute('data-i18n', titleKey);
      this.heroTitleEl.textContent = i18n.t(titleKey);
    }

    if (this.heroSubtitleEl) {
      const subtitleKey = status ? status.subtitleKey : 'confirm.heroSubtitleDefault';
      this.heroSubtitleEl.setAttribute('data-i18n', subtitleKey);
      this.heroSubtitleEl.textContent = i18n.t(subtitleKey);
    }

    if (this.heroIconEl) {
      this.heroIconEl.textContent = status ? status.icon : 'ℹ';
      const modifier = status ? status.modifier : 'is-completed';
      this.heroIconEl.className = `success-badge-circle${modifier ? ` ${modifier}` : ''}`;
    }

    if (this.pnrStatusBadgeEl) {
      // Unknown status: show the raw value rather than a misleading "Confirmed"
      this.pnrStatusBadgeEl.textContent = status ? i18n.t(status.labelKey) : (b.status || '---');
      this.pnrStatusBadgeEl.className = `pnr-status-badge${status?.modifier ? ` ${status.modifier}` : ''}`;
    }

    if (this.paymentStatusDisplayEl) {
      const view = this.getPaymentStatusView(b);
      this.paymentStatusDisplayEl.textContent = i18n.tf(view.key, view.params);
      this.paymentStatusDisplayEl.className = `badge ${view.badgeClass}`;
    }
  }

  /**
   * Payment badge from the backend payment status (Pending / Success / Failed / Refunded),
   * taking the booking status into account; falls back to the booking status when no payment exists.
   * Returns an i18n key, its placeholders and the badge colour class.
   */
  getPaymentStatusView(b) {
    // GET by PNR returns payment.status; GET /bookings/my returns a flat paymentStatus
    const paymentStatus = b.payment?.status || b.paymentStatus || '';
    const bookingStatus = b.status || '';

    if (paymentStatus === 'Refunded') {
      const refund = Number(b.refundAmount);
      return refund > 0
        ? { key: 'confirm.paymentRefundedAmount', params: { amount: refund.toFixed(2) }, badgeClass: 'badge-info' }
        : { key: 'confirm.paymentRefunded', badgeClass: 'badge-info' };
    }

    if (paymentStatus === 'RefundFailed') {
      // The refund is owed but the payment provider rejected it: support follows up manually
      return { key: 'confirm.paymentRefundFailed', badgeClass: 'badge-warning' };
    }

    if (bookingStatus === 'Cancelled') {
      // Cancelled without a refund (e.g. non-refundable fare): the payment was taken, the booking is void
      return paymentStatus === 'Success'
        ? { key: 'confirm.paymentPaidBookingCancelled', badgeClass: 'badge-warning' }
        : { key: 'confirm.paymentBookingCancelled', badgeClass: 'badge-danger' };
    }

    switch (paymentStatus) {
      case 'Success':
        return { key: 'confirm.paymentPaid', badgeClass: 'badge-success' };
      case 'Pending':
        return { key: 'confirm.paymentPending', badgeClass: 'badge-warning' };
      case 'Failed':
        return { key: 'confirm.paymentFailed', badgeClass: 'badge-danger' };
      default:
        break;
    }

    if (bookingStatus === 'Expired') return { key: 'confirm.paymentUnpaidExpired', badgeClass: 'badge-danger' };
    if (bookingStatus === 'Pending') return { key: 'confirm.paymentPending', badgeClass: 'badge-warning' };
    return { key: 'confirm.paymentUnknown', badgeClass: 'badge-warning' };
  }

  /**
   * Last-resort view built from what checkout stored in sessionStorage, used only when the booking
   * cannot be loaded from the API. Shows only values the backend or the booking flow actually produced:
   * no invented airline/airport names, ticket numbers or per-ticket prices.
   */
  renderFromSessionData(session) {
    if (!session) return;

    const flight = session.flight || {};
    const depAirport = flight.departureAirport || {};
    const arrAirport = flight.arrivalAirport || {};

    // heldSeats carries seat number, class and id per held seat; passengers reference them by seatId
    const seatsById = new Map((session.heldSeats || []).map((seat) => [seat.seatId, seat]));

    this.bookingData = {
      id: session.bookingId,
      pnrCode: session.pnrCode,
      status: session.status || 'Confirmed',
      totalAmount: session.totalAmount,
      contactEmail: session.contact?.email || '',
      contactPhone: session.contact?.phoneNumber || '',
      createdAtUtc: session.createdAtUtc,
      airlineName: flight.airline?.name || '',
      flightNumber: flight.flightNumber || '---',
      aircraftModel: flight.aircraftModel || '',
      departureAirportCode: depAirport.iataCode || '---',
      departureAirportName: depAirport.name || '',
      departureCity: depAirport.city || '',
      departureTimeZone: depAirport.timezone || '',
      arrivalAirportCode: arrAirport.iataCode || '---',
      arrivalAirportName: arrAirport.name || '',
      arrivalCity: arrAirport.city || '',
      arrivalTimeZone: arrAirport.timezone || '',
      departureTimeUtc: flight.departureTimeUtc,
      arrivalTimeUtc: flight.arrivalTimeUtc,
      tickets: (session.passengers || []).map((p) => {
        const seat = seatsById.get(p.seatId);
        return {
          // ticketId, ticketNumber and the per-ticket price exist only on the server
          passengerFirstName: p.firstName,
          passengerLastName: p.lastName,
          passportNumber: p.passportNumber,
          seatNumber: seat?.seatNumber || '---',
          seatClass: seat?.seatClass || '',
          baggageOption: p.baggageOption || 'Standard',
          mealOption: p.mealOption || 'Standard',
          price: null
        };
      }),
      payment: {
        paymentMethod: 'CreditCard',
        status: 'Success'
      }
    };

    this.renderBooking();
  }

  copyPnrToClipboard() {
    if (!this.pnrCode) return;

    navigator.clipboard
      .writeText(this.pnrCode)
      .then(() => {
        if (this.copyTextEl) this.copyTextEl.textContent = i18n.t('confirm.copied');
        toast.success(i18n.tf('confirm.copiedToast', { code: this.pnrCode }));
        setTimeout(() => {
          if (this.copyTextEl) this.copyTextEl.textContent = i18n.t('confirm.copyText');
        }, 2000);
      })
      .catch((err) => {
        console.error('Clipboard copy failed:', err);
        toast.error(i18n.tf('confirm.copyFailed', { code: this.pnrCode }));
      });
  }

  showLoading(isLoading) {
    if (this.loadingEl) {
      if (isLoading) {
        this.loadingEl.classList.remove('hidden');
        this.loadingEl.style.display = 'block';
      } else {
        this.loadingEl.classList.add('hidden');
        this.loadingEl.style.display = 'none';
      }
    }
  }

  showLookupFallback(show) {
    if (this.pnrLookupFallbackEl) {
      if (show) {
        this.pnrLookupFallbackEl.classList.remove('hidden');
        this.pnrLookupFallbackEl.style.display = 'block';
      } else {
        this.pnrLookupFallbackEl.classList.add('hidden');
        this.pnrLookupFallbackEl.style.display = 'none';
      }
    }
  }

  showLookupError(msg) {
    if (this.lookupErrorEl) {
      if (msg) {
        this.lookupErrorEl.textContent = msg;
        this.lookupErrorEl.classList.remove('hidden');
      } else {
        this.lookupErrorEl.textContent = '';
        this.lookupErrorEl.classList.add('hidden');
      }
    }
  }

  formatDateOnly(date) {
    return formatDateInTimeZone(date, 'Asia/Baku', i18n.getLanguage());
  }

  formatTimeOnly(date) {
    return formatTimeInTimeZone(date, 'Asia/Baku');
  }

  formatDateTime(date) {
    return formatDateTimeInTimeZone(date, 'Asia/Baku', i18n.getLanguage());
  }

  async downloadBoardingPass(bookingId, buttonEl, ticketId = null) {
    if (!bookingId) return;
    const originalContent = buttonEl ? buttonEl.innerHTML : '';
    if (buttonEl) {
      buttonEl.disabled = true;
      buttonEl.innerHTML = `<span>⏳ ${this.escapeHtml(i18n.t('common.loading'))}</span>`;
    }
    toast.info(i18n.t('confirm.bpPreparing'), i18n.t('confirm.bpExportTitle'));

    try {
      const url = API_CONFIG.ENDPOINTS.BOARDING_PASS(bookingId, ticketId);
      const fileName = ticketId
        ? `boarding-pass-${this.pnrCode}-ticket-${ticketId}.pdf`
        : `boarding-pass-${this.pnrCode}.pdf`;
      await downloadFile(url, fileName);
      toast.success(i18n.t('confirm.bpSuccess'));
    } catch (err) {
      console.error('Boarding pass download failed:', err);
      toast.error(err.message || i18n.t('confirm.bpError'));
    } finally {
      if (buttonEl) {
        buttonEl.disabled = false;
        buttonEl.innerHTML = originalContent;
      }
    }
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

// Instantiate and start on DOMContentLoaded
document.addEventListener('DOMContentLoaded', () => {
  const app = new ConfirmationApp();
  app.init();
});
