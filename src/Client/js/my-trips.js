/**
 * SkyReserve - My Trips Controller (Day 24 / F7)
 * Manages customer itinerary viewing across tabs (Upcoming, Past, Cancelled),
 * booking details modal, cancellation flow with preview, and anonymous PNR lookup.
 * Conforms to taste-skill guidelines: clean, modern, pure vanilla ES6+.
 */

import { initNavbar } from './components/navbar.js';
import { toast } from './components/toast.js';
import { Modal } from './components/modal.js';
import { http, downloadFile } from './api/http.js';
import { API_CONFIG } from './api/config.js';
import { auth } from './auth.js';
import { i18n } from './utils/i18n.js';
import {
  parseUtcDate,
  formatTimeInTimeZone,
  formatDateInTimeZone,
  getTimeZoneNote
} from './utils/timezone.js';
import { getBaggageLabel, getMealLabel } from './utils/ticketOptions.js';

class MyTripsApp {
  constructor() {
    this.currentTab = 'upcoming'; // 'upcoming' | 'past' | 'cancelled'
    this.allBookings = [];
    this.isLoading = false;

    // Elements
    this.tripsListEl = document.getElementById('trips-list');
    this.tripsSkeletonEl = document.getElementById('trips-skeleton');
    this.tripsEmptyEl = document.getElementById('trips-empty');
    this.emptyTitleEl = document.getElementById('empty-title');
    this.emptyDescEl = document.getElementById('empty-desc');
    this.emptyActionBtn = document.getElementById('empty-action-btn');

    this.guestPromptBannerEl = document.getElementById('guest-prompt-banner');
    this.guestLoginLinkEl = document.getElementById('guest-login-link');

    this.tabUpcomingBtn = document.getElementById('tab-upcoming');
    this.tabPastBtn = document.getElementById('tab-past');
    this.tabCancelledBtn = document.getElementById('tab-cancelled');

    this.countUpcomingEl = document.getElementById('count-upcoming');
    this.countPastEl = document.getElementById('count-past');
    this.countCancelledEl = document.getElementById('count-cancelled');

    // Anonymous lookup form
    this.anonLookupFormEl = document.getElementById('anonymous-lookup-form');
    this.lookupPnrInput = document.getElementById('lookup-pnr');
    this.lookupLastnameInput = document.getElementById('lookup-lastname');
    this.btnAnonLookup = document.getElementById('btn-anon-lookup');
  }

  async init() {
    initNavbar('#navbar-container');
    i18n.init();
    // setLanguage has already applied data-i18n; cards and the empty state are built in JS, so redraw them.
    // An open modal keeps its language until it is reopened.
    window.addEventListener('languagechange', () => this.refreshLanguageTexts());

    this.bindEvents();

    // returnUrl must be an absolute path ("/..."); safeRedirect.js rejects relative ones
    if (this.guestLoginLinkEl) {
      this.guestLoginLinkEl.href = `login.html?returnUrl=${encodeURIComponent(window.location.pathname)}`;
    }

    if (!auth.isAuthenticated()) {
      if (this.guestPromptBannerEl) {
        this.guestPromptBannerEl.classList.remove('hidden');
      }
      this.showEmptyState('trips.guestEmptyTitle', 'trips.guestEmptyDesc', true);
      return;
    }

    if (this.guestPromptBannerEl) {
      this.guestPromptBannerEl.classList.add('hidden');
    }

    await this.loadAllBookings();
  }

  bindEvents() {
    // Tab switching
    [this.tabUpcomingBtn, this.tabPastBtn, this.tabCancelledBtn].forEach((btn) => {
      if (btn) {
        btn.addEventListener('click', () => {
          const targetStatus = btn.getAttribute('data-status');
          this.switchTab(targetStatus);
        });
      }
    });

    // Anonymous PNR lookup form
    if (this.anonLookupFormEl) {
      this.anonLookupFormEl.addEventListener('submit', (e) => {
        e.preventDefault();
        this.handleAnonymousLookup();
      });
    }

    // Event delegation on trips list
    if (this.tripsListEl) {
      this.tripsListEl.addEventListener('click', (e) => {
        const copyBtn = e.target.closest('.pnr-tag');
        if (copyBtn) {
          const pnr = copyBtn.getAttribute('data-pnr');
          if (pnr) this.copyPnr(pnr);
          return;
        }

        const detailsBtn = e.target.closest('.btn-trip-details');
        if (detailsBtn) {
          const bookingId = detailsBtn.getAttribute('data-booking-id');
          this.openDetailsModal(bookingId);
          return;
        }

        const cancelBtn = e.target.closest('.btn-trip-cancel');
        if (cancelBtn) {
          const bookingId = cancelBtn.getAttribute('data-booking-id');
          this.initiateCancellation(bookingId);
          return;
        }

        const boardingPassBtn = e.target.closest('.btn-trip-boarding-pass');
        if (boardingPassBtn) {
          const bookingId = boardingPassBtn.getAttribute('data-booking-id');
          this.downloadBoardingPass(bookingId, boardingPassBtn);
          return;
        }
      });
    }
  }

  async loadAllBookings() {
    this.showSkeleton(true);

    try {
      // Fetch all bookings for the authenticated user to populate badges and list
      const response = await http.get(`${API_CONFIG.ENDPOINTS.MY_BOOKINGS}?pageSize=50`);
      this.allBookings = (response && response.items) ? response.items : [];

      this.updateTabCounts();
      this.renderCurrentTab();
    } catch (err) {
      console.error('Error loading user bookings:', err);
      toast.error(err.message || i18n.t('trips.loadErrorToast'));
      this.showEmptyState('trips.loadErrorTitle', 'trips.loadErrorDesc');
    } finally {
      this.showSkeleton(false);
    }
  }

  updateTabCounts() {
    const now = new Date();

    let upcomingCount = 0;
    let pastCount = 0;
    let cancelledCount = 0;

    this.allBookings.forEach((b) => {
      if (b.status === 'Cancelled') {
        cancelledCount++;
      } else {
        const depTime = parseUtcDate(b.departureTimeUtc) || new Date(0);
        if (depTime > now) {
          upcomingCount++;
        } else {
          pastCount++;
        }
      }
    });

    if (this.countUpcomingEl) this.countUpcomingEl.textContent = upcomingCount;
    if (this.countPastEl) this.countPastEl.textContent = pastCount;
    if (this.countCancelledEl) this.countCancelledEl.textContent = cancelledCount;
  }

  switchTab(status) {
    if (this.currentTab === status) return;

    this.currentTab = status;

    // Update active tab buttons
    [
      { btn: this.tabUpcomingBtn, status: 'upcoming' },
      { btn: this.tabPastBtn, status: 'past' },
      { btn: this.tabCancelledBtn, status: 'cancelled' }
    ].forEach(({ btn, status: s }) => {
      if (btn) {
        if (s === this.currentTab) {
          btn.classList.add('active');
        } else {
          btn.classList.remove('active');
        }
      }
    });

    this.renderCurrentTab();
  }

  renderCurrentTab() {
    const now = new Date();

    const filtered = this.allBookings.filter((b) => {
      if (this.currentTab === 'cancelled') {
        return b.status === 'Cancelled';
      }
      if (this.currentTab === 'past') {
        const depTime = parseUtcDate(b.departureTimeUtc) || new Date(0);
        return b.status !== 'Cancelled' && depTime <= now;
      }
      // 'upcoming'
      const depTime = parseUtcDate(b.departureTimeUtc) || new Date(0);
      return b.status !== 'Cancelled' && depTime > now;
    });

    if (filtered.length === 0) {
      const descriptions = {
        upcoming: { title: 'trips.emptyUpcomingTitle', desc: 'trips.emptyUpcomingDesc' },
        past: { title: 'trips.emptyPastTitle', desc: 'trips.emptyPastDesc' },
        cancelled: { title: 'trips.emptyCancelledTitle', desc: 'trips.emptyCancelledDesc' }
      };

      const info = descriptions[this.currentTab] || descriptions.upcoming;
      this.showEmptyState(info.title, info.desc);
      return;
    }

    this.hideEmptyState();
    this.renderTripCards(filtered);
  }

  renderTripCards(trips) {
    if (!this.tripsListEl) return;
    this.tripsListEl.innerHTML = '';

    trips.forEach((trip) => {
      const card = this.createTripCardElement(trip);
      this.tripsListEl.appendChild(card);
    });
  }

  /**
   * Real flight duration from departure/arrival times; "—" when a time is missing.
   */
  formatTripDuration(depDate, arrDate) {
    if (!depDate || !arrDate) return '—';
    const totalMinutes = Math.max(0, Math.floor((arrDate - depDate) / (1000 * 60)));
    return i18n.tf('trips.duration', { h: Math.floor(totalMinutes / 60), m: totalMinutes % 60 });
  }

  /**
   * "Non-stop" / "N stops" from the booked flight's real Stops value; nothing when it is unknown.
   */
  renderStopsLabel(stops, style) {
    if (stops === null || stops === undefined) return '';
    const count = Number(stops);
    if (!Number.isFinite(count) || count < 0) return '';
    const text = count === 0
      ? i18n.t('trips.direct')
      : (count === 1 ? i18n.t('trips.stopsOne') : i18n.tf('trips.stopsMany', { count }));
    const color = count === 0 ? 'var(--color-success-text)' : 'var(--color-warning-text)';
    return `<div style="${style} color: ${color};">${this.escapeHtml(text)}</div>`;
  }

  /**
   * Status pill class and text: cancelled, completed (departed) or confirmed.
   */
  getStatusView(trip, depDate) {
    if (trip.status === 'Cancelled') {
      return { statusClass: 'trip-status-cancelled', statusText: i18n.t('trips.statusCancelled') };
    }
    if (depDate && depDate <= new Date()) {
      return { statusClass: 'trip-status-completed', statusText: i18n.t('trips.statusCompleted') };
    }
    return { statusClass: 'trip-status-confirmed', statusText: i18n.t('trips.statusConfirmed') };
  }

  classLabel(seatClass) {
    return i18n.t(seatClass === 'Business' ? 'seatmap.classBusiness' : 'seatmap.classEconomy');
  }

  /**
   * Backend stores the payment method as a code ("CreditCard"); unknown values are shown as they are.
   */
  paymentMethodLabel(method) {
    return !method || method === 'CreditCard' ? i18n.t('confirm.paymentMethodCard') : method;
  }

  /**
   * Redraws the JS-built empty state or trip cards in the current language.
   */
  refreshLanguageTexts() {
    const emptyVisible = this.tripsEmptyEl && !this.tripsEmptyEl.classList.contains('hidden');
    if (emptyVisible && this.lastEmptyState) {
      const { titleKey, descKey, isAuthAction } = this.lastEmptyState;
      this.showEmptyState(titleKey, descKey, isAuthAction);
    } else if (this.allBookings.length > 0) {
      this.renderCurrentTab();
    }
  }

  createTripCardElement(trip) {
    const card = document.createElement('div');
    card.className = 'trip-card';

    const depDate = parseUtcDate(trip.departureTimeUtc);
    const arrDate = parseUtcDate(trip.arrivalTimeUtc);
    const lang = i18n.getLanguage();
    const depTzNote = getTimeZoneNote(trip.departureTimeZone, lang);
    const arrTzNote = getTimeZoneNote(trip.arrivalTimeZone, lang);

    const durationText = this.formatTripDuration(depDate, arrDate);

    // Status Pill
    const isCancelled = trip.status === 'Cancelled';
    const isPast = depDate && depDate <= new Date() && !isCancelled;
    const { statusClass, statusText } = this.getStatusView(trip, depDate);

    // Passengers summary
    const tickets = trip.tickets || [];
    const passengerCount = tickets.length;
    const passengerSummary = tickets
      .map((t) => `${this.escapeHtml(t.passengerFirstName)} ${(this.escapeHtml(t.passengerLastName) || '')[0]}.`)
      .join(', ') || this.escapeHtml(i18n.t('trips.onePassenger'));

    const seatsSummary = tickets
      .map((t) => `${this.escapeHtml(t.seatNumber)} (${this.escapeHtml(this.classLabel(t.seatClass))})`)
      .join(', ') || this.escapeHtml(i18n.t('trips.noSeats'));

    const totalAmountStr = Number(trip.totalAmount || 0).toFixed(2);

    // Cancel Button condition: Only confirmed & upcoming flights
    const canCancel = !isCancelled && !isPast;

    card.innerHTML = `
      <div class="trip-card-header">
        <div class="trip-meta-left">
          <span class="airline-flight-pill">
            <span>✈️</span> ${this.escapeHtml(trip.airlineName || 'SkyReserve')} (${this.escapeHtml(trip.flightNumber || '---')})
          </span>
          <span class="pnr-tag" data-pnr="${this.escapeHtml(trip.pnrCode)}" title="${this.escapeHtml(i18n.t('trips.copyPnrTitle'))}">
            <span>📋</span> ${this.escapeHtml(trip.pnrCode)}
          </span>
        </div>
        <span class="trip-status-pill ${statusClass}">${statusText}</span>
      </div>

      <div class="trip-card-body">
        <!-- Departure Endpoint -->
        <div class="route-point">
          <div class="route-point-time">${depDate ? formatTimeInTimeZone(depDate, trip.departureTimeZone) : '--:--'}</div>
          <div style="font-size: 10.5px; color: var(--color-text-muted); margin-bottom: 2px;">${this.escapeHtml(depTzNote)}</div>
          <div class="route-point-code">${this.escapeHtml(trip.departureAirportCode || '—')}</div>
          <div class="route-point-city">${this.escapeHtml(trip.departureCity || '—')}</div>
          <div class="route-point-date">${depDate ? formatDateInTimeZone(depDate, trip.departureTimeZone, lang) : '---'}</div>
        </div>

        <!-- Middle Visualizer -->
        <div class="route-middle-indicator">
          <div class="flight-duration-badge">${durationText}</div>
          <div class="flight-travel-line">
            <span class="flight-travel-icon">✈</span>
          </div>
          ${this.renderStopsLabel(trip.stops, 'font-size: var(--text-xs); font-weight: 600; margin-top: 2px;')}
        </div>

        <!-- Arrival Endpoint -->
        <div class="route-point" style="text-align: right;">
          <div class="route-point-time">${arrDate ? formatTimeInTimeZone(arrDate, trip.arrivalTimeZone) : '--:--'}</div>
          <div style="font-size: 10.5px; color: var(--color-text-muted); margin-bottom: 2px;">${this.escapeHtml(arrTzNote)}</div>
          <div class="route-point-code">${this.escapeHtml(trip.arrivalAirportCode || '—')}</div>
          <div class="route-point-city">${this.escapeHtml(trip.arrivalCity || '—')}</div>
          <div class="route-point-date">${arrDate ? formatDateInTimeZone(arrDate, trip.arrivalTimeZone, lang) : '---'}</div>
        </div>
      </div>

      <div class="trip-card-footer">
        <div class="trip-passenger-info">
          <span class="passenger-summary-text">${i18n.tf('trips.passengersSummary', { count: passengerCount, names: passengerSummary })}</span>
          <span class="trip-seats-pill">${i18n.tf('trips.seatsSummary', { seats: seatsSummary })}</span>
        </div>

        <div class="trip-price-actions">
          <span class="trip-price-total">${totalAmountStr} AZN</span>
          <div class="trip-action-buttons">
            <button type="button" class="btn btn-outline btn-sm btn-trip-details" data-booking-id="${trip.id}">
              ${this.escapeHtml(i18n.t('trips.btnDetails'))}
            </button>
            <a href="confirmation.html?pnr=${encodeURIComponent(trip.pnrCode)}" class="btn btn-ghost btn-sm" title="${this.escapeHtml(i18n.t('trips.btnTicketTitle'))}">
              ${this.escapeHtml(i18n.t('trips.btnTicket'))}
            </a>
            ${
              !isCancelled
                ? `<button type="button" class="btn btn-outline btn-sm btn-trip-boarding-pass" data-booking-id="${trip.id}" title="${this.escapeHtml(i18n.t('trips.btnBoardingPassTitle'))}">
                     🎫 Boarding Pass
                   </button>`
                : ''
            }
            ${
              trip.flightId
                ? `<a href="tracking.html?flightId=${trip.flightId}" class="btn btn-ghost btn-sm" title="${this.escapeHtml(i18n.t('trips.btnTrackTitle'))}">
                     ${this.escapeHtml(i18n.t('trips.btnTrack'))}
                   </a>`
                : ''
            }
            ${
              canCancel
                ? `<button type="button" class="btn btn-danger btn-sm btn-trip-cancel" data-booking-id="${trip.id}">
                     ${this.escapeHtml(i18n.t('trips.btnCancel'))}
                   </button>`
                : ''
            }
          </div>
        </div>
      </div>
    `;

    return card;
  }

  copyPnr(pnr) {
    navigator.clipboard
      .writeText(pnr)
      .then(() => {
        toast.success(i18n.tf('trips.copied', { pnr }));
      })
      .catch(() => {
        toast.error(i18n.tf('trips.copyFailed', { pnr }));
      });
  }

  async handleAnonymousLookup() {
    if (!this.lookupPnrInput || !this.lookupLastnameInput) return;

    const pnr = this.lookupPnrInput.value.trim().toUpperCase();
    const lastName = this.lookupLastnameInput.value.trim();

    if (!pnr) {
      toast.warning(i18n.t('trips.lookupPnrRequired'));
      this.lookupPnrInput.focus();
      return;
    }

    if (!lastName) {
      toast.warning(i18n.t('trips.lookupLastNameRequired'));
      this.lookupLastnameInput.focus();
      return;
    }

    if (this.btnAnonLookup) {
      this.btnAnonLookup.disabled = true;
      this.btnAnonLookup.textContent = i18n.t('trips.lookupSearching');
    }

    try {
      const response = await http.get(
        `${API_CONFIG.ENDPOINTS.BOOKING_BY_PNR}/${encodeURIComponent(pnr)}?lastName=${encodeURIComponent(lastName)}`
      );

      if (response && response.pnrCode) {
        toast.success(i18n.tf('trips.lookupFound', { pnr: response.pnrCode }));
        this.openDetailsModal(response);
      } else {
        toast.error(i18n.t('trips.lookupNotFound'));
      }
    } catch (err) {
      console.error('Anonymous PNR lookup error:', err);
      toast.error(err.message || i18n.t('trips.lookupMismatch'));
    } finally {
      if (this.btnAnonLookup) {
        this.btnAnonLookup.disabled = false;
        this.btnAnonLookup.textContent = i18n.t('trips.btnLookup');
      }
    }
  }

  openDetailsModal(bookingOrId) {
    let trip = null;
    if (typeof bookingOrId === 'object' && bookingOrId !== null) {
      trip = bookingOrId;
    } else {
      trip = this.allBookings.find((b) => String(b.id) === String(bookingOrId));
    }

    if (!trip) {
      toast.error(i18n.t('trips.bookingNotFound'));
      return;
    }

    const depDate = parseUtcDate(trip.departureTimeUtc);
    const arrDate = parseUtcDate(trip.arrivalTimeUtc);
    const lang = i18n.getLanguage();
    const depTzNote = getTimeZoneNote(trip.departureTimeZone, lang);
    const arrTzNote = getTimeZoneNote(trip.arrivalTimeZone, lang);

    const durationText = this.formatTripDuration(depDate, arrDate);

    const { statusClass, statusText } = this.getStatusView(trip, depDate);

    const tickets = trip.tickets || [];
    const isConfirmed = trip.status === 'Confirmed';
    // The boarding pass endpoint requires a signed-in owner; an anonymous PNR lookup would get 401
    const canDownloadBoardingPass = isConfirmed && auth.isAuthenticated();
    const ticketsRowsHtml = tickets.map((t, idx) => {
      const priceStr = Number(t.price || 0).toFixed(2);
      return `
        <tr>
          <td><strong>${idx + 1}</strong></td>
          <td>
            <strong>${this.escapeHtml(t.passengerFirstName)} ${this.escapeHtml(t.passengerLastName)}</strong>
            <div style="font-size: 11px; color: var(--color-text-muted);">
              <span>🧳 ${this.escapeHtml(getBaggageLabel(t.baggageOption))}</span> • 
              <span>🍽️ ${this.escapeHtml(getMealLabel(t.mealOption))}</span>
            </div>
          </td>
          <td>${this.escapeHtml(t.passportNumber || '---')}</td>
          <td><span class="seat-pill">${this.escapeHtml(t.seatNumber)}</span></td>
          <td>${this.escapeHtml(this.classLabel(t.seatClass))}</td>
          <td style="font-family: var(--font-mono, monospace); font-size: var(--text-xs); color: var(--color-text-muted);">
            ${this.escapeHtml(t.ticketNumber || `${trip.pnrCode}-${idx + 1}`)}
          </td>
          <td style="text-align: right; font-weight: var(--font-weight-bold);">${priceStr} AZN</td>
          ${
            canDownloadBoardingPass
              ? `<td style="text-align: center;">
                   <button type="button" class="btn btn-ghost btn-sm btn-ticket-boarding-pass" data-booking-id="${trip.id}" data-ticket-id="${t.ticketId}" title="${this.escapeHtml(i18n.t('trips.ticketBpTitle'))}">
                     🎫 PDF
                   </button>
                 </td>`
              : ''
          }
        </tr>
      `;
    }).join('');

    const modalBody = `
      <div>
        <!-- Flight Itinerary Box -->
        <div class="modal-flight-box">
          <div class="modal-flight-header">
            <strong>✈️ ${this.escapeHtml(trip.airlineName || 'SkyReserve')} (${this.escapeHtml(trip.flightNumber || '---')})</strong>
            <div style="display: flex; gap: var(--space-2); align-items: center;">
              ${
                trip.flightId
                  ? `<a href="tracking.html?flightId=${trip.flightId}" class="btn btn-outline btn-sm" title="${this.escapeHtml(i18n.t('trips.btnTrackTitle'))}">
                       ${this.escapeHtml(i18n.t('trips.btnTrack'))}
                     </a>`
                  : ''
              }
              ${
                canDownloadBoardingPass
                  ? `<button type="button" class="btn btn-outline btn-sm btn-modal-all-boarding-pass" data-booking-id="${trip.id}" title="${this.escapeHtml(i18n.t('trips.allBpTitle'))}">
                       🎫 Boarding Pass (PDF)
                     </button>`
                  : ''
              }
              <span class="trip-status-pill ${statusClass}">${statusText}</span>
            </div>
          </div>

          <div style="display: flex; justify-content: space-between; align-items: center; gap: var(--space-4);">
            <div>
              <div style="font-size: var(--text-xl); font-weight: var(--font-weight-extrabold); color: var(--color-heading);">
                ${depDate ? formatTimeInTimeZone(depDate, trip.departureTimeZone) : '--:--'}
              </div>
              <div style="font-size: 10.5px; color: var(--color-text-muted); margin-bottom: 2px;">
                ${this.escapeHtml(depTzNote)}
              </div>
              <div style="font-weight: var(--font-weight-bold); color: var(--color-primary);">
                ${this.escapeHtml(trip.departureAirportCode)} — ${this.escapeHtml(trip.departureCity)}
              </div>
              <div style="font-size: var(--text-xs); color: var(--color-text-muted); margin-top: 2px;">
                ${this.escapeHtml(trip.departureAirportName || '')}
              </div>
              <div style="font-size: var(--text-xs); color: var(--color-text-muted);">
                ${depDate ? formatDateInTimeZone(depDate, trip.departureTimeZone, lang) : '---'}
              </div>
            </div>

            <div style="text-align: center; flex: 1; max-width: 160px;">
              <div style="font-size: var(--text-xs); color: var(--color-text-muted); margin-bottom: 2px;">${durationText}</div>
              <div style="height: 2px; background: var(--color-border); position: relative; display: flex; align-items: center; justify-content: center;">
                <span style="background: var(--color-bg-subtle); padding: 0 4px; font-size: var(--text-xs); color: var(--color-primary);">✈</span>
              </div>
              ${this.renderStopsLabel(trip.stops, 'font-size: 11px; font-weight: 600; margin-top: 2px;')}
            </div>

            <div style="text-align: right;">
              <div style="font-size: var(--text-xl); font-weight: var(--font-weight-extrabold); color: var(--color-heading);">
                ${arrDate ? formatTimeInTimeZone(arrDate, trip.arrivalTimeZone) : '--:--'}
              </div>
              <div style="font-size: 10.5px; color: var(--color-text-muted); margin-bottom: 2px;">
                ${this.escapeHtml(arrTzNote)}
              </div>
              <div style="font-weight: var(--font-weight-bold); color: var(--color-primary);">
                ${this.escapeHtml(trip.arrivalAirportCode)} — ${this.escapeHtml(trip.arrivalCity)}
              </div>
              <div style="font-size: var(--text-xs); color: var(--color-text-muted); margin-top: 2px;">
                ${this.escapeHtml(trip.arrivalAirportName || '')}
              </div>
              <div style="font-size: var(--text-xs); color: var(--color-text-muted);">
                ${arrDate ? formatDateInTimeZone(arrDate, trip.arrivalTimeZone, lang) : '---'}
              </div>
            </div>
          </div>
        </div>

        <!-- Passengers & Tickets Table -->
        <div class="modal-section-title">
          <span>👥</span> ${this.escapeHtml(i18n.t('trips.modalPassengersTitle'))}
        </div>
        <div style="overflow-x: auto;">
          <table class="modal-tickets-table">
            <thead>
              <tr>
                <th>#</th>
                <th>${this.escapeHtml(i18n.t('trips.colPassenger'))}</th>
                <th>${this.escapeHtml(i18n.t('trips.colDocument'))}</th>
                <th>${this.escapeHtml(i18n.t('trips.colSeat'))}</th>
                <th>${this.escapeHtml(i18n.t('trips.colClass'))}</th>
                <th>${this.escapeHtml(i18n.t('trips.colTicket'))}</th>
                <th style="text-align: right;">${this.escapeHtml(i18n.t('trips.colPrice'))}</th>
                ${canDownloadBoardingPass ? `<th style="text-align: center;">${this.escapeHtml(i18n.t('confirm.colBoardingPass'))}</th>` : ''}
              </tr>
            </thead>
            <tbody>
              ${ticketsRowsHtml}
            </tbody>
          </table>
        </div>

        <!-- Metadata & Payment Box -->
        <div class="modal-section-title">
          <span>💳</span> ${this.escapeHtml(i18n.t('trips.modalPaymentTitle'))}
        </div>
        <div class="modal-meta-grid">
          <div class="meta-item">
            <span class="meta-label">${this.escapeHtml(i18n.t('trips.paymentMethodLabel'))}</span>
            <span class="meta-value">${this.escapeHtml(this.paymentMethodLabel(trip.payment?.paymentMethod))}</span>
          </div>
          <div class="meta-item">
            <span class="meta-label">${this.escapeHtml(i18n.t('trips.transactionLabel'))}</span>
            <span class="meta-value" style="font-family: var(--font-mono, monospace); font-size: var(--text-xs);">
              ${this.escapeHtml(trip.payment?.transactionReference || `TXN-${trip.pnrCode}`)}
            </span>
          </div>
          <div class="meta-item">
            <span class="meta-label">${this.escapeHtml(i18n.t('trips.contactEmailLabel'))}</span>
            <span class="meta-value">${this.escapeHtml(trip.contactEmail || '---')}</span>
          </div>
          <div class="meta-item">
            <span class="meta-label">${this.escapeHtml(i18n.t('trips.contactPhoneLabel'))}</span>
            <span class="meta-value">${this.escapeHtml(trip.contactPhone || '---')}</span>
          </div>
          <div class="meta-item" style="grid-column: span 2; border-top: 1px dashed var(--color-border); padding-top: var(--space-2); margin-top: 2px; display: flex; flex-direction: row; justify-content: space-between; align-items: center;">
            <span style="font-weight: var(--font-weight-bold); font-size: var(--text-base); color: var(--color-heading);">${this.escapeHtml(i18n.t('trips.totalLabel'))}</span>
            <span style="font-size: var(--text-xl); font-weight: var(--font-weight-extrabold); color: var(--color-primary);">
              ${Number(trip.totalAmount || 0).toFixed(2)} AZN
            </span>
          </div>
        </div>
      </div>
    `;

    const modal = new Modal({
      title: i18n.tf('trips.detailsTitle', { pnr: trip.pnrCode }),
      body: modalBody,
      confirmText: i18n.t('trips.detailsPrint'),
      cancelText: i18n.t('common.close'),
      onConfirm: () => {
        window.location.href = `confirmation.html?pnr=${encodeURIComponent(trip.pnrCode)}`;
      }
    });

    modal.open();
    if (modal.backdropEl) {
      modal.backdropEl.classList.add('modal-details-backdrop');

      modal.backdropEl.addEventListener('click', (e) => {
        const ticketPassBtn = e.target.closest('.btn-ticket-boarding-pass');
        if (ticketPassBtn) {
          const bId = ticketPassBtn.getAttribute('data-booking-id');
          const tId = ticketPassBtn.getAttribute('data-ticket-id');
          this.downloadBoardingPass(bId, ticketPassBtn, tId);
          return;
        }

        const allPassBtn = e.target.closest('.btn-modal-all-boarding-pass');
        if (allPassBtn) {
          const bId = allPassBtn.getAttribute('data-booking-id');
          this.downloadBoardingPass(bId, allPassBtn);
          return;
        }
      });
    }
  }

  async initiateCancellation(bookingId) {
    const cancelBtn = this.tripsListEl ? this.tripsListEl.querySelector(`.btn-trip-cancel[data-booking-id="${bookingId}"]`) : null;
    if (cancelBtn) {
      cancelBtn.disabled = true;
      cancelBtn.textContent = i18n.t('trips.calculating');
    }

    try {
      // 1. Fetch cancellation preview from backend
      const preview = await http.get(API_CONFIG.ENDPOINTS.CANCEL_PREVIEW(bookingId));

      if (!preview) {
        toast.error(i18n.t('trips.previewFailed'));
        return;
      }

      if (!preview.canCancel) {
        const modal = new Modal({
          title: i18n.tf('trips.cannotCancelTitle', { pnr: preview.pnrCode }),
          body: `
            <div class="alert alert-danger" style="margin-bottom: var(--space-4);">
              <span class="alert-icon">⚠️</span>
              <div class="alert-content">
                <div class="alert-title">${this.escapeHtml(i18n.t('trips.cannotCancelHeading'))}</div>
                <div class="alert-message">${this.escapeHtml(preview.reason || i18n.t('trips.cannotCancelDefault'))}</div>
              </div>
            </div>
          `,
          confirmText: i18n.t('trips.understood'),
          showCancel: false
        });
        modal.open();
        return;
      }

      // 2. Open cancellation confirmation modal with itemized refund breakdown
      const modalBody = `
        <div>
          <div class="alert alert-warning" style="margin-bottom: var(--space-4);">
            <span class="alert-icon">⚠️</span>
            <div class="alert-content">
              <div class="alert-title">${this.escapeHtml(i18n.t('trips.cancelWarnTitle'))}</div>
              <div class="alert-message">
                ${this.escapeHtml(i18n.t('trips.cancelWarnDesc'))}
              </div>
            </div>
          </div>

          <div class="cancel-preview-box">
            <div class="cancel-calc-row">
              <span>${this.escapeHtml(i18n.t('trips.originalAmount'))}</span>
              <strong>${Number(preview.totalAmount || 0).toFixed(2)} AZN</strong>
            </div>
            <div class="cancel-calc-row">
              <span>${this.escapeHtml(i18n.tf('trips.penalty', { percent: 100 - Number(preview.refundPercentage || 0) }))}</span>
              <span style="color: var(--color-danger); font-weight: 600;">-${Number(preview.penaltyAmount || 0).toFixed(2)} AZN</span>
            </div>
            <div class="cancel-calc-row">
              <span>${this.escapeHtml(i18n.t('trips.refundPercent'))}</span>
              <span class="badge badge-subtle">${preview.refundPercentage}%</span>
            </div>
            <div class="cancel-calc-row total-refund">
              <span>${this.escapeHtml(i18n.t('trips.refundAmount'))}</span>
              <span>${Number(preview.refundAmount || 0).toFixed(2)} AZN</span>
            </div>
          </div>

          <div style="font-size: var(--text-xs); color: var(--color-text-muted); line-height: 1.5;">
            <strong>${this.escapeHtml(i18n.t('trips.airlineRule'))}</strong> ${this.escapeHtml(preview.reason)}
            <br>
            ${this.escapeHtml(i18n.t('trips.refundTiming'))}
          </div>
        </div>
      `;

      const modal = new Modal({
        title: i18n.tf('trips.cancelConfirmTitle', { pnr: preview.pnrCode }),
        body: modalBody,
        confirmText: i18n.t('trips.cancelConfirmBtn'),
        cancelText: i18n.t('trips.cancelDismiss'),
        onConfirm: async () => {
          try {
            await http.post(API_CONFIG.ENDPOINTS.CANCEL_BOOKING(bookingId));
            toast.success(i18n.tf('trips.cancelSuccess', { amount: Number(preview.refundAmount || 0).toFixed(2) }));
            
            // Reload all bookings and switch to cancelled tab
            await this.loadAllBookings();
            this.switchTab('cancelled');
          } catch (cancelErr) {
            console.error('Cancellation failed:', cancelErr);
            toast.error(cancelErr.message || i18n.t('trips.cancelError'));
          }
        }
      });

      modal.open();
      if (modal.backdropEl) {
        modal.backdropEl.classList.add('modal-cancel-backdrop');
        const confirmBtn = modal.backdropEl.querySelector('.btn-modal-confirm');
        if (confirmBtn) {
          confirmBtn.classList.remove('btn-primary');
          confirmBtn.classList.add('btn-danger');
        }
      }
    } catch (err) {
      console.error('Failed to get cancel preview:', err);
      toast.error(err.message || i18n.t('trips.previewError'));
    } finally {
      if (cancelBtn) {
        cancelBtn.disabled = false;
        cancelBtn.textContent = i18n.t('trips.btnCancel');
      }
    }
  }

  showSkeleton(show) {
    if (this.tripsSkeletonEl) {
      if (show) {
        this.tripsSkeletonEl.classList.remove('hidden');
        if (this.tripsListEl) this.tripsListEl.classList.add('hidden');
      } else {
        this.tripsSkeletonEl.classList.add('hidden');
        if (this.tripsListEl) this.tripsListEl.classList.remove('hidden');
      }
    }
  }

  /**
   * @param {string} titleKey i18n key
   * @param {string} descKey i18n key
   * @param {boolean} [isAuthAction] the button leads to sign-in instead of a flight search
   */
  showEmptyState(titleKey, descKey, isAuthAction = false) {
    this.lastEmptyState = { titleKey, descKey, isAuthAction };
    if (this.tripsEmptyEl) {
      if (this.emptyTitleEl) this.emptyTitleEl.textContent = i18n.t(titleKey);
      if (this.emptyDescEl) this.emptyDescEl.textContent = i18n.t(descKey);
      if (this.emptyActionBtn) {
        if (isAuthAction) {
          this.emptyActionBtn.textContent = i18n.t('trips.guestLogin');
          this.emptyActionBtn.href = `login.html?returnUrl=${encodeURIComponent(window.location.pathname)}`;
        } else {
          this.emptyActionBtn.textContent = i18n.t('trips.emptySearchBtn');
          this.emptyActionBtn.href = 'index.html';
        }
      }
      this.tripsEmptyEl.classList.remove('hidden');
    }
    if (this.tripsListEl) {
      this.tripsListEl.innerHTML = '';
      this.tripsListEl.classList.add('hidden');
    }
  }

  hideEmptyState() {
    if (this.tripsEmptyEl) {
      this.tripsEmptyEl.classList.add('hidden');
    }
    if (this.tripsListEl) {
      this.tripsListEl.classList.remove('hidden');
    }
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
        ? `boarding-pass-${bookingId}-ticket-${ticketId}.pdf`
        : `boarding-pass-${bookingId}.pdf`;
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

  formatDateOnly(date) {
    return formatDateInTimeZone(date, 'Asia/Baku', i18n.getLanguage());
  }

  formatTimeOnly(date) {
    return formatTimeInTimeZone(date, 'Asia/Baku');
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
  const app = new MyTripsApp();
  app.init();
});
