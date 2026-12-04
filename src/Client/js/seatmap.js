/**
 * SkyReserve - Interactive Seat Map Module (Day 22)
 * Renders stylized aircraft fuselage, seat grid, tooltips, and real-time selection summary.
 */

import { http } from './api/http.js';
import { API_CONFIG } from './api/config.js';
import { initNavbar } from './components/navbar.js';
import { toast } from './components/toast.js';
import { auth } from './auth.js';
import { i18n } from './utils/i18n.js';
import {
  formatDateTimeInTimeZone,
  getTimeZoneNoteInline
} from './utils/timezone.js';

function escapeHtml(str) {
  if (str === null || str === undefined) return '';
  return String(str)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

class SeatMapApp {
  constructor() {
    this.urlParams = new URLSearchParams(window.location.search);
    this.flightId = parseInt(this.urlParams.get('flightId') || '0', 10);
    this.passengersCount = Math.max(1, Math.min(9, parseInt(this.urlParams.get('passengers') || '1', 10)));

    // State
    this.flight = null;
    this.seatMapData = null;
    this.selectedSeats = new Map(); // seatId -> seatObject
    this.holdTimerInterval = null;
    this.holdExpiresAt = null;
    this.pollingInterval = null;
    this.isPollingActive = false;

    // DOM Elements
    this.summaryRouteEl = document.getElementById('summary-route');
    this.summaryFlightNumberEl = document.getElementById('summary-flight-number');
    this.summaryAircraftEl = document.getElementById('summary-aircraft');
    this.summaryDateTimeEl = document.getElementById('summary-datetime');
    this.summaryPassengersEl = document.getElementById('summary-passengers');
    this.btnBackFlightsEl = document.getElementById('btn-back-flights');

    this.loadingEl = document.getElementById('seatmap-loading');
    this.errorEl = document.getElementById('seatmap-error');
    this.errorTextEl = document.getElementById('seatmap-error-text');
    this.btnRetryEl = document.getElementById('btn-retry-seatmap');
    this.fuselageContainerEl = document.getElementById('fuselage-container');
    this.cabinClassNavEl = document.getElementById('cabin-class-nav');
    this.cabinGridEl = document.getElementById('cabin-grid');

    this.selectionCounterEl = document.getElementById('selection-counter');
    this.selectedSeatsContainerEl = document.getElementById('selected-seats-container');
    this.noSeatsPlaceholderEl = document.getElementById('no-seats-placeholder');
    this.totalPriceValEl = document.getElementById('total-price-val');

    this.btnContinueEl = document.getElementById('btn-continue');
    this.btnCheckoutEl = document.getElementById('btn-checkout');
    this.btnReleaseHoldEl = document.getElementById('btn-release-hold');
    this.adminNoticeEl = document.getElementById('seatmap-admin-notice');

    this.mobileScrollHintEl = document.querySelector('.mobile-scroll-hint');

    this.holdTimerCardEl = document.getElementById('hold-timer-card');
    this.timerCountdownEl = document.getElementById('timer-countdown');

    this.init();
  }

  async init() {
    // Initialize common navigation & i18n
    initNavbar('#navbar-container');
    i18n.init();

    window.addEventListener('languagechange', () => {
      this.renderFlightSummary();
      this.renderCabinGrid();
      this.updateSelectionSummary();
    });

    // The route stays "Loading..." in the chosen language until the flight arrives
    if (this.summaryRouteEl) this.summaryRouteEl.textContent = i18n.t('common.loading');
    this.updateSelectionSummary();
    window.addEventListener('auth:login', () => this.applyAdminRestrictionGuard());
    window.addEventListener('auth:logout', () => this.applyAdminRestrictionGuard());

    // Update back button link with search query if preserved
    if (this.btnBackFlightsEl && document.referrer && document.referrer.includes('flights.html')) {
      this.btnBackFlightsEl.href = document.referrer;
    }

    if (!this.flightId || isNaN(this.flightId)) {
      this.showError(i18n.t('seatmap.invalidFlight'));
      return;
    }

    // Attach retry button listener
    if (this.btnRetryEl) {
      this.btnRetryEl.addEventListener('click', () => {
        this.loadFlightAndSeatMap();
      });
    }

    // Attach action button listeners (will be used in Operations 2 & 3)
    this.setupEventListeners();

    // Load initial data
    await this.loadFlightAndSeatMap();
    this.applyAdminRestrictionGuard();
  }

  setupEventListeners() {
    if (this.btnContinueEl) {
      this.btnContinueEl.addEventListener('click', () => this.handleContinueToHold());
    }

    if (this.btnReleaseHoldEl) {
      this.btnReleaseHoldEl.addEventListener('click', () => this.handleReleaseHolds());
    }

    if (this.btnCheckoutEl) {
      this.btnCheckoutEl.addEventListener('click', () => this.handleProceedToCheckout());
    }

    this.setupVisibilityListener();
    this.setupGridKeyboardNavigation();

    window.addEventListener('beforeunload', () => {
      this.stopPolling();
      this.clearHoldTimer();
    });
  }

  setupVisibilityListener() {
    document.addEventListener('visibilitychange', () => {
      if (document.hidden) {
        // Tab is hidden / backgrounded: pause polling to save bandwidth & battery
        this.stopPolling();
      } else {
        // Tab restored: immediately poll once and resume 8-second interval
        this.pollSeatStatus();
        this.startPolling();
      }
    });
  }

  setupGridKeyboardNavigation() {
    if (!this.cabinGridEl) return;

    this.cabinGridEl.addEventListener('keydown', (e) => {
      const target = e.target;
      if (!target || !target.classList.contains('seat-btn')) return;

      const rowEl = target.closest('.cabin-row');
      if (!rowEl) return;

      const currentRowNum = parseInt(rowEl.dataset.rowNumber, 10);
      const seatNumber = target.dataset.seatNumber;
      const colLetter = seatNumber.replace(/[0-9]/g, '');

      let nextBtn = null;

      if (e.key === 'ArrowRight') {
        e.preventDefault();
        const seatsInRow = Array.from(rowEl.querySelectorAll('.seat-btn'));
        const idx = seatsInRow.indexOf(target);
        if (idx !== -1 && idx < seatsInRow.length - 1) {
          nextBtn = seatsInRow[idx + 1];
        }
      } else if (e.key === 'ArrowLeft') {
        e.preventDefault();
        const seatsInRow = Array.from(rowEl.querySelectorAll('.seat-btn'));
        const idx = seatsInRow.indexOf(target);
        if (idx > 0) {
          nextBtn = seatsInRow[idx - 1];
        }
      } else if (e.key === 'ArrowDown') {
        e.preventDefault();
        const nextRowEl = this.cabinGridEl.querySelector(`.cabin-row[data-row-number="${currentRowNum + 1}"]`);
        if (nextRowEl) {
          nextBtn = nextRowEl.querySelector(`.seat-btn[data-seat-number="${currentRowNum + 1}${colLetter}"]`);
          if (!nextBtn) {
            nextBtn = nextRowEl.querySelector('.seat-btn');
          }
        }
      } else if (e.key === 'ArrowUp') {
        e.preventDefault();
        const prevRowEl = this.cabinGridEl.querySelector(`.cabin-row[data-row-number="${currentRowNum - 1}"]`);
        if (prevRowEl) {
          nextBtn = prevRowEl.querySelector(`.seat-btn[data-seat-number="${currentRowNum - 1}${colLetter}"]`);
          if (!nextBtn) {
            nextBtn = prevRowEl.querySelector('.seat-btn');
          }
        }
      }

      if (nextBtn) {
        nextBtn.focus();
      }
    });
  }

  startPolling() {
    this.stopPolling();
    this.isPollingActive = true;

    this.pollingInterval = setInterval(() => {
      this.pollSeatStatus();
    }, 8000);
  }

  stopPolling() {
    if (this.pollingInterval) {
      clearInterval(this.pollingInterval);
      this.pollingInterval = null;
    }
    this.isPollingActive = false;
  }

  async pollSeatStatus() {
    if (!this.flightId || document.hidden) return;

    try {
      const statusData = await http.get(API_CONFIG.ENDPOINTS.SEAT_MAP_STATUS(this.flightId));
      if (!statusData || !Array.isArray(statusData.seats)) return;

      this.applySeatStatusDelta(statusData.seats);
    } catch (err) {
      console.debug('Seat status polling failed (will retry in next cycle):', err);
    }
  }

  applySeatStatusDelta(statusItems) {
    const nonAvailableMap = new Map();
    statusItems.forEach((item) => {
      nonAvailableMap.set(item.seatId, item);
    });

    if (!this.cabinGridEl) return;
    const seatButtons = this.cabinGridEl.querySelectorAll('.seat-btn');

    seatButtons.forEach((btn) => {
      const seatId = parseInt(btn.dataset.seatId, 10);
      const seatNumber = btn.dataset.seatNumber;
      const seatClass = btn.dataset.seatClass;
      const price = parseFloat(btn.dataset.price || '0');
      const classAz = this.classLabel(seatClass);

      const nonAvailableItem = nonAvailableMap.get(seatId);

      if (nonAvailableItem) {
        const isHeldByMe = Boolean(nonAvailableItem.heldByMe);
        // Statuses arrive as strings (JsonStringEnumConverter); numeric values follow SeatStatus:
        // Available = 0, Occupied = 1, Held = 2, Blocked = 3
        const statusStr = typeof nonAvailableItem.status === 'string'
          ? nonAvailableItem.status
          : (['Available', 'Occupied', 'Held', 'Blocked'][nonAvailableItem.status] || 'Blocked');

        if (isHeldByMe) {
          this.setSeatNumberContent(btn, seatNumber, classAz, price);
          btn.dataset.status = 'Held';
          btn.className = 'seat-btn seat-selected';
          btn.setAttribute('aria-pressed', 'true');
          btn.setAttribute('aria-label', this.seatAria(seatNumber, classAz, price, i18n.t('seatmap.statusMine')));
          if (this.isHoldActive) {
            btn.disabled = true;
          }
        } else if (statusStr === 'Occupied') {
          if (this.selectedSeats.has(seatId)) {
            this.removeSeatSelection(seatId);
            toast.warning(i18n.tf('seatmap.seatSoldRemoved', { seat: seatNumber }));
          }
          const occupant = this.getOccupantInfo(nonAvailableItem.occupantType);
          if (occupant.type) {
            btn.dataset.occupantType = occupant.type;
          } else {
            delete btn.dataset.occupantType;
          }
          btn.dataset.status = 'Occupied';
          const occIcon = occupant.icon;
          const occLabel = occupant.label;

          btn.className = 'seat-btn seat-occupied';
          btn.disabled = true;
          btn.setAttribute('aria-pressed', 'false');
          btn.setAttribute('aria-label', this.seatAria(seatNumber, classAz, null, this.occupiedStatus(occupant)));
          btn.innerHTML = `
            ${occIcon ? `<span class="seat-occupant-icon" aria-hidden="true">${occIcon}</span>` : ''}
            <span class="seat-tooltip" role="tooltip">${escapeHtml(seatNumber)} • ${escapeHtml(occLabel)} • ${classAz}</span>
          `;
        } else if (statusStr === 'Held') {
          if (this.selectedSeats.has(seatId)) {
            this.removeSeatSelection(seatId);
            toast.warning(i18n.tf('seatmap.seatHeldRemoved', { seat: seatNumber }));
          }
          this.setSeatNumberContent(btn, seatNumber, classAz, price);
          btn.dataset.status = 'Held';
          btn.className = 'seat-btn seat-held';
          btn.disabled = true;
          btn.setAttribute('aria-pressed', 'false');
          btn.setAttribute('aria-label', this.seatAria(seatNumber, classAz, price, i18n.t('seatmap.statusHeld')));
        } else {
          // Blocked (e.g. by an admin): not selectable
          if (this.selectedSeats.has(seatId)) {
            this.removeSeatSelection(seatId);
            toast.warning(i18n.tf('seatmap.seatBlockedRemoved', { seat: seatNumber }));
          }
          this.setSeatNumberContent(btn, seatNumber, classAz, price);
          btn.dataset.status = 'Blocked';
          btn.className = 'seat-btn seat-blocked';
          btn.disabled = true;
          btn.setAttribute('aria-pressed', 'false');
          btn.setAttribute('aria-label', this.seatAria(seatNumber, classAz, null, i18n.t('seatmap.statusBlocked')));
        }
      } else {
        // Seat is Available (the status feed lists only non-available seats)
        if (!this.selectedSeats.has(seatId)) {
          // A freed seat (e.g. a cancelled booking) must lose its passenger icon
          this.setSeatNumberContent(btn, seatNumber, classAz, price);
          btn.dataset.status = 'Available';
          btn.className = 'seat-btn seat-available';
          btn.disabled = this.isHoldActive;
          btn.setAttribute('aria-pressed', 'false');
          btn.setAttribute('aria-label', this.seatAria(seatNumber, classAz, price, i18n.t('seatmap.statusAvailable')));
        }
      }
    });
  }

  /**
   * Icon and label for an occupied seat. Only a real passenger type from the API gets an icon;
   * without one the seat is shown as plainly occupied (no invented gender).
   */
  getOccupantInfo(occupantType) {
    switch (occupantType) {
      case 'Male':
        return { type: 'Male', icon: '👨', label: i18n.t('seatmap.occupantMale') };
      case 'Female':
        return { type: 'Female', icon: '👩', label: i18n.t('seatmap.occupantFemale') };
      case 'Child':
        return { type: 'Child', icon: '🧒', label: i18n.t('seatmap.occupantChild') };
      default:
        return { type: null, icon: '', label: i18n.t('seatmap.occupantUnknown') };
    }
  }

  /**
   * Shows the seat number and price tooltip (any non-occupied state) and drops occupant data.
   * Skips the DOM write when the seat already shows its number, so polling does not churn the grid.
   */
  classLabel(seatClass) {
    return i18n.t(seatClass === 'Business' ? 'seatmap.classBusiness' : 'seatmap.classEconomy');
  }

  occupiedStatus(occupant) {
    return occupant.type
      ? i18n.tf('seatmap.statusOccupiedBy', { who: occupant.label })
      : i18n.t('seatmap.statusOccupied');
  }

  // Screen reader label; occupied seats are announced without a price
  seatAria(seatNumber, classLabel, price, status) {
    const details = price === null ? status : `${price.toFixed(2)} AZN, ${status}`;
    return i18n.tf('seatmap.seatAria', { seat: seatNumber, cls: classLabel, details });
  }

  setSeatNumberContent(btn, seatNumber, classAz, price) {
    delete btn.dataset.occupantType;
    if (btn.querySelector('.seat-number-label')) return;

    btn.innerHTML = `
      <span class="seat-number-label">${escapeHtml(seatNumber)}</span>
      <span class="seat-tooltip" role="tooltip">${escapeHtml(seatNumber)} • ${classAz} • ${price.toFixed(2)} ₼</span>
    `;
  }

  async loadFlightAndSeatMap() {
    this.setLoading(true);

    try {
      // Parallel fetch: Flight Details + Seat Map
      const [flightRes, seatMapRes] = await Promise.all([
        http.get(API_CONFIG.ENDPOINTS.FLIGHT_DETAILS(this.flightId)),
        http.get(API_CONFIG.ENDPOINTS.SEAT_MAP(this.flightId))
      ]);

      this.flight = flightRes;
      this.seatMapData = seatMapRes;

      this.renderFlightSummary();
      this.renderCabinGrid();
      this.updateSelectionSummary();

      // Check if user has active holds for this flight (e.g. on page refresh or revisit)
      if (auth.isAuthenticated()) {
        await this.checkExistingHolds();
      }

      this.setLoading(false);
      this.startPolling();
    } catch (err) {
      console.error('Failed to load seat map data:', err);
      this.showError(err.message || i18n.t('seatmap.loadError'));
    }
  }

  renderFlightSummary() {
    if (!this.flight) return;

    const origCity = this.flight.departureAirport?.city || i18n.t('flights.origin');
    const origCode = this.flight.departureAirport?.iataCode || 'GYD';
    const destCity = this.flight.arrivalAirport?.city || i18n.t('flights.destination');
    const destCode = this.flight.arrivalAirport?.iataCode || '---';

    if (this.summaryRouteEl) {
      this.summaryRouteEl.textContent = `${origCity} (${origCode}) ➔ ${destCity} (${destCode})`;
    }

    if (this.summaryFlightNumberEl) {
      const airline = this.flight.airline?.name || this.seatMapData?.airlineName || '';
      this.summaryFlightNumberEl.textContent = `${this.flight.flightNumber} • ${airline}`;
    }

    if (this.summaryAircraftEl) {
      this.summaryAircraftEl.textContent = this.flight.aircraftModel || this.seatMapData?.aircraftModel || 'Airbus A320';
    }

    if (this.summaryDateTimeEl && this.flight.departureTimeUtc) {
      const tz = this.flight.departureAirport?.timezone;
      const lang = i18n.getLanguage();
      this.summaryDateTimeEl.textContent = `${formatDateTimeInTimeZone(this.flight.departureTimeUtc, tz, lang)} (${getTimeZoneNoteInline(tz, lang)})`;
    }

    if (this.summaryPassengersEl) {
      const word = i18n.t(this.passengersCount === 1 ? 'search.passengerSingle' : 'search.passengerPlural');
      this.summaryPassengersEl.textContent = `${this.passengersCount} ${word}`;
    }
  }

  renderCabinGrid() {
    if (!this.cabinGridEl || !this.seatMapData || !this.seatMapData.rows) return;

    if (this.mobileScrollHintEl) {
      this.mobileScrollHintEl.style.display = '';
    }

    this.cabinGridEl.innerHTML = '';

    // 1. Column layout per seat class, derived from the seat data (A320/A321/B738: 3-3, B777: 3-4-3)
    const layouts = this.buildCabinLayouts(this.seatMapData.rows);

    // 2. Cabin sections (one per seat class) with their real row ranges
    this.cabinSections = this.buildCabinSections(this.seatMapData.rows);
    const sectionByClass = new Map(this.cabinSections.map((section) => [section.seatClass, section]));
    const allRowNumbers = this.seatMapData.rows.map((row) => row.rowNumber);
    this.allRowsRange = { from: Math.min(...allRowNumbers), to: Math.max(...allRowNumbers) };

    let lastClass = null;

    this.seatMapData.rows.forEach((row) => {
      const section = sectionByClass.get(row.seatClass);
      // Tab group of this row; the row, its divider, header and exit marker share it so they filter together
      const rowCabinClass = section.cabinClass;

      // Cabin Class Divider + column header at the start of each class section
      if (row.seatClass !== lastClass) {
        const divider = document.createElement('div');
        divider.className = 'cabin-divider';
        divider.dataset.cabinClass = rowCabinClass;
        const badge = document.createElement('span');
        badge.className = `cabin-badge ${section.badgeStyle}`;
        badge.textContent = i18n.tf(`seatmap.badge${section.seatClass}`, section, section.seatClass);
        divider.appendChild(badge);
        this.cabinGridEl.appendChild(divider);
        this.cabinGridEl.appendChild(this.createColumnsHeader(layouts.get(row.seatClass), rowCabinClass));
        lastClass = row.seatClass;
      }

      // Exit Row Marker
      if (row.isExitRow) {
        const exitMarker = document.createElement('div');
        exitMarker.className = 'exit-row-marker';
        exitMarker.dataset.cabinClass = rowCabinClass;
        exitMarker.innerHTML = `
          <span>${i18n.t('seatmap.exitRow')}</span>
          <span>${i18n.t('seatmap.exitRowRight')}</span>
        `;
        this.cabinGridEl.appendChild(exitMarker);
      }

      // Cabin Row Container
      const rowEl = document.createElement('div');
      rowEl.className = 'cabin-row';
      rowEl.id = `cabin-row-${row.rowNumber}`;
      rowEl.dataset.rowNumber = row.rowNumber;
      rowEl.dataset.cabinClass = rowCabinClass;

      // Left Row Number
      const leftRowNum = document.createElement('span');
      leftRowNum.className = 'row-number';
      leftRowNum.textContent = row.rowNumber;
      rowEl.appendChild(leftRowNum);

      // Render Seats in the columns of this cabin class; a missing seat leaves an empty slot
      const layout = layouts.get(row.seatClass);
      rowEl.style.gridTemplateColumns = layout.gridTemplate;
      const seatsByCol = new Map();
      row.seats.forEach((s) => seatsByCol.set(s.columnLetter, s));

      layout.letters.forEach((letter) => {
        rowEl.appendChild(this.createSeatElement(seatsByCol.get(letter)));
        if (layout.aisleAfter.has(letter)) {
          rowEl.appendChild(this.createAisleGap());
        }
      });

      // Right Row Number
      const rightRowNum = document.createElement('span');
      rightRowNum.className = 'row-number';
      rightRowNum.textContent = row.rowNumber;
      rowEl.appendChild(rightRowNum);

      this.cabinGridEl.appendChild(rowEl);
    });

    // 3. Cabin Section "Bütün salonu göstər" toggle button
    const toggleWrapper = document.createElement('div');
    toggleWrapper.className = 'cabin-all-toggle-wrapper';
    const toggleBtn = document.createElement('button');
    toggleBtn.type = 'button';
    toggleBtn.className = 'btn-toggle-all-seats';
    toggleBtn.id = 'btn-toggle-all-seats';
    toggleBtn.textContent = i18n.tf('seatmap.showAllRows', this.allRowsRange);
    toggleWrapper.appendChild(toggleBtn);
    this.cabinGridEl.appendChild(toggleWrapper);

    const firstCabinClass = this.cabinSections[0]?.cabinClass || 'all';
    toggleBtn.addEventListener('click', () => {
      this.filterCabinClass(this.activeCabinClass === 'all' ? firstCabinClass : 'all');
    });

    // 4. Build tabs from the sections; keep the current tab if this aircraft still has it
    this.setupCabinClassNav();
    const keepCurrent = this.activeCabinClass === 'all'
      || this.cabinSections.some((section) => section.cabinClass === this.activeCabinClass);
    this.filterCabinClass(keepCurrent ? this.activeCabinClass : firstCabinClass);
  }

  /**
   * Groups rows by backend seat class (front to back) and computes each section's real row range.
   * Only classes that exist in the seat data get a section, so e.g. no Premium tab on A320/B777.
   * @returns {Array<{seatClass: string, cabinClass: string, badgeStyle: string, icon: string, from: number, to: number}>}
   */
  buildCabinSections(rows) {
    const styles = {
      First: { cabinClass: 'first', badgeStyle: 'business', icon: '💎' },
      Business: { cabinClass: 'business', badgeStyle: 'business', icon: '👑' },
      PremiumEconomy: { cabinClass: 'premium', badgeStyle: 'premium', icon: '⭐' },
      Economy: { cabinClass: 'economy', badgeStyle: 'standard-econ', icon: '💺' }
    };

    const sections = new Map();
    rows.forEach((row) => {
      const existing = sections.get(row.seatClass);
      if (existing) {
        existing.from = Math.min(existing.from, row.rowNumber);
        existing.to = Math.max(existing.to, row.rowNumber);
      } else {
        const style = styles[row.seatClass]
          || { cabinClass: String(row.seatClass).toLowerCase(), badgeStyle: 'standard-econ', icon: '💺' };
        sections.set(row.seatClass, { seatClass: row.seatClass, ...style, from: row.rowNumber, to: row.rowNumber });
      }
    });

    return [...sections.values()].sort((a, b) => a.from - b.from);
  }

  /**
   * Builds the column layout of each seat class from the seat data itself.
   * Columns are the column letters present in that class; an aisle sits between two
   * neighbouring columns when both are aisle seats (backend isAisle), e.g. C|D for 3-3
   * and C|D, G|H for the B777 3-4-3 economy cabin.
   * @returns {Map<string, {letters: string[], aisleAfter: Set<string>, gridTemplate: string}>}
   */
  buildCabinLayouts(rows) {
    const aisleByClass = new Map(); // seatClass -> Map(letter -> isAisle)

    rows.forEach((row) => {
      if (!aisleByClass.has(row.seatClass)) {
        aisleByClass.set(row.seatClass, new Map());
      }
      const letterMap = aisleByClass.get(row.seatClass);
      row.seats.forEach((seat) => {
        letterMap.set(seat.columnLetter, Boolean(letterMap.get(seat.columnLetter)) || Boolean(seat.isAisle));
      });
    });

    const layouts = new Map();
    aisleByClass.forEach((letterMap, seatClass) => {
      const letters = [...letterMap.keys()].sort();
      const aisleAfter = new Set();
      for (let i = 0; i < letters.length - 1; i++) {
        if (letterMap.get(letters[i]) && letterMap.get(letters[i + 1])) {
          aisleAfter.add(letters[i]);
        }
      }

      const tracks = ['28px'];
      letters.forEach((letter) => {
        tracks.push('40px');
        if (aisleAfter.has(letter)) tracks.push('24px');
      });
      tracks.push('28px');

      layouts.set(seatClass, { letters, aisleAfter, gridTemplate: tracks.join(' ') });
    });

    return layouts;
  }

  createColumnsHeader(layout, cabinClass) {
    const headerRow = document.createElement('div');
    headerRow.className = 'columns-header-row';
    headerRow.setAttribute('aria-hidden', 'true');
    headerRow.dataset.cabinClass = cabinClass;
    headerRow.style.gridTemplateColumns = layout.gridTemplate;

    headerRow.appendChild(document.createElement('div'));
    layout.letters.forEach((letter) => {
      const cell = document.createElement('div');
      cell.textContent = letter;
      headerRow.appendChild(cell);
      if (layout.aisleAfter.has(letter)) {
        headerRow.appendChild(this.createAisleGap());
      }
    });
    headerRow.appendChild(document.createElement('div'));

    return headerRow;
  }

  createAisleGap() {
    const aisle = document.createElement('div');
    aisle.className = 'aisle-gap';
    aisle.setAttribute('aria-hidden', 'true');
    return aisle;
  }

  setupCabinClassNav() {
    if (!this.cabinClassNavEl) return;

    this.cabinClassNavEl.innerHTML = '';

    (this.cabinSections || []).forEach((section) => {
      const title = i18n.t(`seatmap.tab${section.seatClass}`, section.seatClass);
      const range = i18n.tf('seatmap.rowRange', section);

      const tab = document.createElement('button');
      tab.type = 'button';
      tab.className = 'cabin-nav-tab';
      tab.dataset.class = section.cabinClass;
      tab.setAttribute('role', 'tab');
      tab.setAttribute('aria-selected', 'false');
      tab.title = `${title} (${range})`;

      // The icon lives only here; translation strings carry plain text
      const titleEl = document.createElement('span');
      titleEl.className = 'tab-title';
      const iconEl = document.createElement('span');
      iconEl.className = 'tab-icon';
      iconEl.setAttribute('aria-hidden', 'true');
      iconEl.textContent = section.icon;
      const textEl = document.createElement('span');
      textEl.textContent = title;
      titleEl.append(iconEl, ' ', textEl);

      const rangeEl = document.createElement('span');
      rangeEl.className = 'tab-range';
      rangeEl.textContent = range;

      tab.append(titleEl, rangeEl);
      tab.addEventListener('click', (e) => {
        e.preventDefault();
        this.filterCabinClass(section.cabinClass);
      });

      this.cabinClassNavEl.appendChild(tab);
    });
  }

  filterCabinClass(selectedClass) {
    this.activeCabinClass = selectedClass;

    // 1. Update tab buttons active & aria-selected state
    const navTabs = this.cabinClassNavEl ? this.cabinClassNavEl.querySelectorAll('.cabin-nav-tab') : [];
    navTabs.forEach((tab) => {
      const isActive = tab.dataset.class === selectedClass;
      tab.classList.toggle('active', isActive);
      tab.setAttribute('aria-selected', isActive ? 'true' : 'false');
    });

    // 2. Filter rows, dividers, and exit markers
    if (this.cabinGridEl) {
      const elements = this.cabinGridEl.querySelectorAll('[data-cabin-class]');
      elements.forEach((el) => {
        const elClass = el.dataset.cabinClass;
        const matches = (selectedClass === 'all' || elClass === selectedClass);
        el.classList.toggle('cabin-hidden', !matches);
      });
    }

    // 3. Update "Bütün salonu göstər" toggle button state
    const toggleBtn = document.getElementById('btn-toggle-all-seats');
    if (toggleBtn) {
      if (selectedClass === 'all') {
        toggleBtn.textContent = i18n.t('seatmap.showSectionRows');
        toggleBtn.classList.add('active');
      } else {
        toggleBtn.textContent = i18n.tf('seatmap.showAllRows', this.allRowsRange || {});
        toggleBtn.classList.remove('active');
      }
    }

    // 4. Cockpit nose: visible for the front-most section and for the full cabin
    const cockpitNose = document.querySelector('.cockpit-nose');
    if (cockpitNose) {
      const frontClass = this.cabinSections?.[0]?.cabinClass;
      cockpitNose.style.display = (selectedClass === frontClass || selectedClass === 'all') ? 'flex' : 'none';
    }

    // 5. Scroll fuselage smoothly into view
    if (this.fuselageContainerEl) {
      this.fuselageContainerEl.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    }
  }

  createSeatElement(seat) {
    if (!seat) {
      const space = document.createElement('div');
      space.className = 'seat-empty-space';
      space.setAttribute('aria-hidden', 'true');
      return space;
    }

    const btn = document.createElement('button');
    btn.type = 'button';
    btn.id = `seat-${seat.id}`;
    btn.dataset.seatId = seat.id;
    btn.dataset.seatNumber = seat.seatNumber;
    btn.dataset.seatClass = seat.seatClass;
    btn.dataset.price = seat.price;
    btn.dataset.status = seat.status;

    const isAvailable = seat.status === 'Available';
    const isOccupied = seat.status === 'Occupied';
    const isHeld = seat.status === 'Held';
    const isHeldByMe = Boolean(seat.heldByMe);

    // Initial classes
    btn.className = 'seat-btn';
    if (isHeldByMe) {
      btn.classList.add('seat-selected');
      this.selectedSeats.set(seat.id, seat);
    } else if (isAvailable) {
      btn.classList.add('seat-available');
    } else if (isOccupied) {
      btn.classList.add('seat-occupied');
      btn.disabled = true;
    } else if (isHeld) {
      btn.classList.add('seat-held');
      btn.disabled = true;
    } else {
      btn.classList.add('seat-blocked');
      btn.disabled = true;
    }

    // Accessible Label & Content
    const classAz = this.classLabel(seat.seatClass);
    let statusAz = i18n.t('seatmap.statusAvailable');
    let occupantIcon = '';
    let occupantLabel = '';

    if (isOccupied) {
      const occupant = this.getOccupantInfo(seat.occupantType);
      if (occupant.type) {
        btn.dataset.occupantType = occupant.type;
      }
      occupantIcon = occupant.icon;
      occupantLabel = occupant.label;
      statusAz = this.occupiedStatus(occupant);
    } else if (isHeld) {
      statusAz = i18n.t('seatmap.statusHeld');
    } else if (isHeldByMe) {
      statusAz = i18n.t('seatmap.statusMine');
    } else if (!isAvailable) {
      statusAz = i18n.t('seatmap.statusBlocked');
    }

    btn.setAttribute('aria-label', this.seatAria(seat.seatNumber, classAz, isOccupied ? null : seat.price, statusAz));
    btn.setAttribute('aria-pressed', isHeldByMe ? 'true' : 'false');

    // Inner label & Tooltip
    if (isOccupied) {
      btn.innerHTML = `
        ${occupantIcon ? `<span class="seat-occupant-icon" aria-hidden="true">${occupantIcon}</span>` : ''}
        <span class="seat-tooltip" role="tooltip">${escapeHtml(seat.seatNumber)} • ${escapeHtml(occupantLabel)} • ${classAz}</span>
      `;
    } else {
      btn.innerHTML = `
        <span class="seat-number-label">${escapeHtml(seat.seatNumber)}</span>
        <span class="seat-tooltip" role="tooltip">${escapeHtml(seat.seatNumber)} • ${classAz} • ${seat.price.toFixed(2)} ₼</span>
      `;
    }

    // Click handler for selection
    btn.addEventListener('click', () => this.handleSeatClick(seat, btn));

    return btn;
  }

  handleSeatClick(seat, btnEl) {
    if (seat.status !== 'Available' && !seat.heldByMe && !this.selectedSeats.has(seat.id)) {
      return;
    }

    // Toggle selection
    if (this.selectedSeats.has(seat.id)) {
      this.selectedSeats.delete(seat.id);
      btnEl.classList.remove('seat-selected');
      btnEl.classList.add('seat-available');
      btnEl.setAttribute('aria-pressed', 'false');
    } else {
      if (this.selectedSeats.size >= this.passengersCount) {
        toast.warning(
          i18n.tf('seatmap.maxSeats', { count: this.passengersCount })
        );
        return;
      }

      this.selectedSeats.set(seat.id, seat);
      btnEl.classList.add('seat-selected');
      btnEl.classList.remove('seat-available');
      btnEl.setAttribute('aria-pressed', 'true');
    }

    this.updateSelectionSummary();
  }

  removeSeatSelection(seatId) {
    if (!this.selectedSeats.has(seatId)) return;

    this.selectedSeats.delete(seatId);

    const btnEl = document.getElementById(`seat-${seatId}`);
    if (btnEl) {
      btnEl.classList.remove('seat-selected');
      btnEl.classList.add('seat-available');
      btnEl.setAttribute('aria-pressed', 'false');
    }

    this.updateSelectionSummary();
  }

  updateSelectionSummary() {
    const selectedCount = this.selectedSeats.size;

    // Counter badge
    if (this.selectionCounterEl) {
      this.selectionCounterEl.textContent = i18n.tf('seatmap.counter', { selected: selectedCount, total: this.passengersCount });
    }

    // Render pills in sidebar
    if (this.selectedSeatsContainerEl) {
      if (selectedCount === 0) {
        this.selectedSeatsContainerEl.innerHTML = `
          <div class="no-seats-selected" id="no-seats-placeholder">
            ${escapeHtml(i18n.t('seatmap.placeholderSelect'))}
          </div>
        `;
      } else {
        this.selectedSeatsContainerEl.innerHTML = '';
        this.selectedSeats.forEach((seat) => {
          const pill = document.createElement('div');
          pill.className = 'selected-seat-pill';
          const isBiz = seat.seatClass === 'Business';
          const classAz = escapeHtml(this.classLabel(seat.seatClass));

          pill.innerHTML = `
            <div style="display: flex; align-items: center; gap: var(--space-2);">
              <span class="selected-seat-id">${escapeHtml(seat.seatNumber)}</span>
              <span class="badge ${isBiz ? 'badge-warning' : 'badge-subtle'}" style="font-size: 10px; padding: 2px 6px;">
                ${classAz}
              </span>
            </div>
            <div style="display: flex; align-items: center;">
              <span class="selected-seat-price">${seat.price.toFixed(2)} ₼</span>
              <button
                type="button"
                class="selected-seat-remove"
                data-seat-id="${seat.id}"
                aria-label="${escapeHtml(i18n.tf('seatmap.removeSeatAria', { seat: seat.seatNumber }))}"
                title="${escapeHtml(i18n.t('seatmap.removeSeatTitle'))}"
              >✕</button>
            </div>
          `;

          const removeBtn = pill.querySelector('.selected-seat-remove');
          if (removeBtn) {
            removeBtn.addEventListener('click', (e) => {
              e.stopPropagation();
              this.removeSeatSelection(seat.id);
            });
          }

          this.selectedSeatsContainerEl.appendChild(pill);
        });
      }
    }

    // Total price
    let totalPrice = 0;
    this.selectedSeats.forEach((s) => {
      totalPrice += s.price;
    });

    if (this.totalPriceValEl) {
      this.totalPriceValEl.textContent = `${totalPrice.toFixed(2)} ₼`;
    }

    // Continue button state
    if (this.btnContinueEl) {
      if (auth.isAuthenticated() && auth.isAdmin()) {
        this.btnContinueEl.disabled = true;
        this.btnContinueEl.textContent = i18n.t('common.adminCannotBook');
      } else if (selectedCount === this.passengersCount) {
        this.btnContinueEl.disabled = false;
        this.btnContinueEl.textContent = `${i18n.t('seatmap.btnContinue')} (${totalPrice.toFixed(2)} ₼)`;
      } else {
        this.btnContinueEl.disabled = true;
        const remaining = this.passengersCount - selectedCount;
        this.btnContinueEl.textContent = `${i18n.t('seatmap.btnContinue')} (${i18n.tf('seatmap.btnContinueSelectMore', { count: remaining })})`;
      }
    }

    this.applyAdminRestrictionGuard();
  }

  applyAdminRestrictionGuard() {
    const isAdminUser = auth.isAuthenticated() && auth.isAdmin();

    if (isAdminUser) {
      auth.renderAdminRestrictionNotice(this.adminNoticeEl);
      if (this.btnContinueEl) {
        this.btnContinueEl.disabled = true;
        this.btnContinueEl.textContent = i18n.t('common.adminCannotBook');
      }
      if (this.btnCheckoutEl) {
        this.btnCheckoutEl.disabled = true;
      }
    } else {
      if (this.adminNoticeEl) {
        this.adminNoticeEl.classList.add('hidden');
        this.adminNoticeEl.innerHTML = '';
      }
      if (this.btnCheckoutEl) {
        this.btnCheckoutEl.disabled = false;
      }
    }
  }

  async checkExistingHolds() {
    try {
      const myHolds = await http.get(API_CONFIG.ENDPOINTS.MY_HOLDS(this.flightId));
      if (myHolds && myHolds.heldSeats && myHolds.heldSeats.length > 0 && myHolds.remainingSeconds > 0) {
        this.selectedSeats.clear();
        myHolds.heldSeats.forEach((item) => {
          const seat = this.findSeatById(item.seatId);
          if (seat) {
            this.selectedSeats.set(seat.id, seat);
            const btnEl = document.getElementById(`seat-${seat.id}`);
            if (btnEl) {
              btnEl.classList.add('seat-selected');
              btnEl.classList.remove('seat-available');
              btnEl.setAttribute('aria-pressed', 'true');
            }
          }
        });

        this.updateSelectionSummary();
        this.startHoldCountdown(myHolds.remainingSeconds, myHolds.expiresAtUtc);
        this.setHoldActiveState(true);
      }
    } catch (err) {
      console.debug('No existing active holds found for user:', err);
    }
  }

  async handleContinueToHold() {
    // 1. Guard authentication and role
    if (!auth.isAuthenticated()) {
      toast.info(i18n.t('seatmap.loginToHold'));
      auth.requireAuth();
      return;
    }

    if (auth.isAdmin()) {
      toast.warning(auth.ADMIN_BOOKING_RESTRICTION_MSG, i18n.t('common.adminRestrictionTitle'));
      return;
    }

    // 2. Validate selected seats
    if (this.selectedSeats.size !== this.passengersCount) {
      toast.warning(i18n.tf('seatmap.selectForAll', { count: this.passengersCount }));
      return;
    }

    const seatIds = Array.from(this.selectedSeats.keys());
    this.setButtonBusy(this.btnContinueEl, true, i18n.t('seatmap.locking'));

    try {
      const result = await http.post(API_CONFIG.ENDPOINTS.SEAT_HOLDS(this.flightId), { seatIds });
      toast.success(i18n.t('seatmap.holdSuccess'));

      this.startHoldCountdown(result.remainingSeconds || 600, result.expiresAtUtc);
      this.setHoldActiveState(true);
    } catch (err) {
      console.error('Failed to create seat hold:', err);

      // HttpError exposes the HTTP status as statusCode (see api/http.js)
      if (err.statusCode === 409) {
        toast.error(i18n.t('seatmap.holdConflict'));
        // Drop the stale selection (it may contain the taken seats), then refresh the map
        // so the taken seats show as held/occupied and the user picks again
        this.selectedSeats.clear();
        await this.loadFlightAndSeatMap();
      } else {
        toast.error(err.message || i18n.t('seatmap.holdError'));
      }
    } finally {
      this.setButtonBusy(this.btnContinueEl, false);
      this.updateSelectionSummary();
    }
  }

  async handleReleaseHolds() {
    this.setButtonBusy(this.btnReleaseHoldEl, true, i18n.t('seatmap.releasing'));

    try {
      await http.del(API_CONFIG.ENDPOINTS.SEAT_HOLDS(this.flightId));
      this.clearHoldTimer();
      this.setHoldActiveState(false);
      this.selectedSeats.clear();
      toast.info(i18n.t('seatmap.released'));
      await this.loadFlightAndSeatMap();
    } catch (err) {
      console.error('Failed to release seat holds:', err);
      toast.error(i18n.tf('seatmap.releaseError', { error: err.message || '' }));
    } finally {
      this.setButtonBusy(this.btnReleaseHoldEl, false, i18n.t('seatmap.btnReleaseHold'));
      this.updateSelectionSummary();
    }
  }

  handleProceedToCheckout() {
    if (!auth.requireAuth()) return;

    if (auth.isAdmin()) {
      toast.warning(auth.ADMIN_BOOKING_RESTRICTION_MSG, i18n.t('common.adminRestrictionTitle'));
      return;
    }

    // Navigate to checkout with flightId and passengersCount
    window.location.href = `checkout.html?flightId=${this.flightId}&passengers=${this.passengersCount}`;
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

      if (this.timerCountdownEl) {
        this.timerCountdownEl.textContent = formatted;
      }

      if (diffSeconds <= 0) {
        this.clearHoldTimer();
        toast.warning(i18n.t('seatmap.holdExpired'));
        this.setHoldActiveState(false);
        this.selectedSeats.clear();
        this.loadFlightAndSeatMap();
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

  setHoldActiveState(isActive) {
    this.isHoldActive = isActive;

    if (this.holdTimerCardEl) {
      this.holdTimerCardEl.classList.toggle('is-active', isActive);
      this.holdTimerCardEl.style.display = isActive ? 'block' : 'none';
    }

    if (this.btnContinueEl) {
      this.btnContinueEl.classList.toggle('hidden', isActive);
      this.btnContinueEl.style.display = isActive ? 'none' : 'block';
    }

    if (this.btnCheckoutEl) {
      this.btnCheckoutEl.classList.toggle('hidden', !isActive);
      this.btnCheckoutEl.style.display = isActive ? 'block' : 'none';
    }

    if (this.btnReleaseHoldEl) {
      this.btnReleaseHoldEl.classList.toggle('hidden', !isActive);
      this.btnReleaseHoldEl.style.display = isActive ? 'block' : 'none';
    }

    // Disable modifying seats on map directly while hold is active
    const seatButtons = this.cabinGridEl ? this.cabinGridEl.querySelectorAll('.seat-btn') : [];
    seatButtons.forEach((btn) => {
      if (isActive) {
        btn.disabled = true;
      } else {
        const isOccupied = btn.classList.contains('seat-occupied');
        const isHeld = btn.classList.contains('seat-held');
        const isBlocked = btn.classList.contains('seat-blocked');
        btn.disabled = isOccupied || isHeld || isBlocked;
      }
    });

    // Disable pill remove buttons while hold is active
    const removeButtons = this.selectedSeatsContainerEl
      ? this.selectedSeatsContainerEl.querySelectorAll('.selected-seat-remove')
      : [];
    removeButtons.forEach((b) => {
      b.disabled = isActive;
      b.style.display = isActive ? 'none' : 'inline-flex';
    });
  }

  findSeatById(seatId) {
    if (!this.seatMapData || !this.seatMapData.rows) return null;
    for (const row of this.seatMapData.rows) {
      for (const seat of row.seats) {
        if (seat.id === seatId) return seat;
      }
    }
    return null;
  }

  setButtonBusy(btn, isBusy, text = null) {
    if (!btn) return;
    btn.disabled = isBusy;
    if (text) {
      btn.textContent = text;
    }
  }

  setLoading(isLoading) {
    if (this.loadingEl) {
      this.loadingEl.classList.toggle('hidden', !isLoading);
      this.loadingEl.style.display = isLoading ? 'block' : 'none';
    }
    if (this.cabinClassNavEl) {
      this.cabinClassNavEl.classList.toggle('hidden', isLoading);
      this.cabinClassNavEl.style.display = isLoading ? 'none' : 'grid';
    }
    if (this.fuselageContainerEl) {
      this.fuselageContainerEl.classList.toggle('hidden', isLoading);
      this.fuselageContainerEl.style.display = isLoading ? 'none' : 'block';
    }
    if (this.mobileScrollHintEl) {
      this.mobileScrollHintEl.style.display = isLoading ? 'none' : '';
    }
    if (this.errorEl) {
      this.errorEl.classList.add('hidden');
      this.errorEl.style.display = 'none';
    }
  }

  showError(message) {
    if (this.loadingEl) {
      this.loadingEl.classList.add('hidden');
      this.loadingEl.style.display = 'none';
    }
    if (this.cabinClassNavEl) {
      this.cabinClassNavEl.classList.add('hidden');
      this.cabinClassNavEl.style.display = 'none';
    }
    if (this.fuselageContainerEl) {
      this.fuselageContainerEl.classList.add('hidden');
      this.fuselageContainerEl.style.display = 'none';
    }
    if (this.mobileScrollHintEl) {
      this.mobileScrollHintEl.style.display = 'none';
    }
    if (this.summaryRouteEl && !this.flight) {
      this.summaryRouteEl.textContent = i18n.t('seatmap.noData');
    }
    if (this.errorEl) {
      this.errorEl.classList.remove('hidden');
      this.errorEl.style.display = 'block';
      if (this.errorTextEl) {
        this.errorTextEl.textContent = message;
      }
    }
    toast.error(message);
  }

  formatDateTime(date, timeZone = 'Asia/Baku') {
    return formatDateTimeInTimeZone(date, timeZone, i18n.getLanguage());
  }
}

// Instantiate on DOM load
document.addEventListener('DOMContentLoaded', () => {
  new SeatMapApp();
});
