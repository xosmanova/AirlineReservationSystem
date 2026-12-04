/**
 * SkyReserve - Flight Results Controller
 * Fetches, filters, sorts, and renders flight search results from .NET Web API.
 */

import { http } from './api/http.js';
import { API_CONFIG } from './api/config.js';
import { initNavbar } from './components/navbar.js';
import { initFlightSearchForm } from './components/search-form.js?v=0.5';
import { toast } from './components/toast.js';
import { speechService } from './utils/speechSynthesis.js';
import { i18n } from './utils/i18n.js';
import {
  formatTimeInTimeZone,
  formatDateInTimeZone,
  getTimeZoneNote
} from './utils/timezone.js';

// Quick picks shown when the page is opened without a route (same routes as the home page cards)
const POPULAR_ROUTES = [
  { toId: 2, toCode: 'IST', labelKey: 'chips.bakuIstanbul' },
  { toId: 4, toCode: 'DXB', labelKey: 'chips.bakuDubai' },
  { toId: 6, toCode: 'LHR', labelKey: 'chips.bakuLondon' },
  { toId: 7, toCode: 'FRA', labelKey: 'chips.bakuFrankfurt' }
];

class FlightResultsApp {
  constructor() {
    this.searchParams = new URLSearchParams(window.location.search);
    const departureAirportId = parseInt(this.searchParams.get('departureAirportId'), 10);
    const arrivalAirportId = parseInt(this.searchParams.get('arrivalAirportId'), 10);
    // Without both airports there is nothing to search: show route picks instead of a made-up route
    this.hasRoute = departureAirportId > 0 && arrivalAirportId > 0;
    this.routePricesPromise = null;

    this.state = {
      departureAirportId: this.hasRoute ? departureAirportId : null,
      arrivalAirportId: this.hasRoute ? arrivalAirportId : null,
      departureDate: this.searchParams.get('departureDate') || this.getDefaultDate(),
      returnDate: this.searchParams.get('returnDate') || '',
      tripType: this.searchParams.get('tripType') || 'oneway',
      passengersCount: Math.max(1, Math.min(9, parseInt(this.searchParams.get('passengersCount'), 10) || 1)),
      airlineId: null,
      maxStops: null,
      minPrice: null,
      maxPrice: null,
      sortBy: 'price',
      sortDirection: 'asc',
      page: 1,
      pageSize: 10
    };

    this.airports = [];
    this.airlines = [];
    // Last rendered results/error, so a language change can re-render them without a new request
    this.lastResults = null;
    this.lastErrorMessage = null;
    this.init();
  }

  async init() {
    initNavbar('#navbar-container');
    initFlightSearchForm('#flight-search-form');
    i18n.init();

    this.bindDOM();
    this.renderSummaryHeader();
    this.updateMobileFilterButton();
    this.setupEventListeners();
    window.addEventListener('languagechange', () => this.handleLanguageChange());

    await Promise.all([this.loadAirlines(), this.loadAirports()]);
    this.populateModifyForm();
    await this.fetchFlights();
  }

  bindDOM() {
    this.summaryRouteEl = document.getElementById('summary-route');
    this.summaryDateEl = document.getElementById('summary-date');
    this.summaryPassengersEl = document.getElementById('summary-passengers');

    this.resultsContainer = document.getElementById('flight-cards-container');
    this.resultsCountEl = document.getElementById('results-count');
    this.btnSpeakResults = document.getElementById('btn-speak-results');
    this.sortSelect = document.getElementById('sort-select');
    this.paginationContainer = document.getElementById('pagination-container');

    // Sidebar filters
    this.airlineFiltersContainer = document.getElementById('airline-filters-list');
    this.stopsRadios = document.querySelectorAll('input[name="stops-filter"]');
    this.minPriceInput = document.getElementById('min-price-input');
    this.maxPriceInput = document.getElementById('max-price-input');
    this.btnApplyPrice = document.getElementById('btn-apply-price');
    this.btnResetFilters = document.getElementById('btn-reset-filters');

    // Mobile filter toggle
    this.btnToggleMobileFilters = document.getElementById('btn-toggle-mobile-filters');
    this.filtersSidebar = document.getElementById('filters-sidebar');
  }

  handleLanguageChange() {
    this.renderSummaryHeader();
    this.updateMobileFilterButton();
    if (!this.hasRoute) {
      this.renderNoRoute();
    } else if (this.lastResults) {
      this.renderResults(this.lastResults.outbound, this.lastResults.inbound, { announce: false });
    } else if (this.lastErrorMessage !== null) {
      this.renderError(this.lastErrorMessage);
    } else if (this.resultsCountEl) {
      this.resultsCountEl.textContent = i18n.t('flights.searching');
    }
  }

  updateMobileFilterButton() {
    if (!this.btnToggleMobileFilters) return;
    const isOpen = this.filtersSidebar?.classList.contains('is-open');
    this.btnToggleMobileFilters.textContent = i18n.t(isOpen ? 'flights.hideFilters' : 'flights.showFilters');
  }

  speechLang() {
    return i18n.getLanguage() === 'en' ? 'en-US' : 'az-AZ';
  }

  setupEventListeners() {
    // Mobile filter sidebar toggle
    if (this.btnToggleMobileFilters && this.filtersSidebar) {
      this.btnToggleMobileFilters.addEventListener('click', () => {
        this.filtersSidebar.classList.toggle('is-open');
        this.updateMobileFilterButton();
      });
    }

    // Sort select change
    if (this.sortSelect) {
      this.sortSelect.addEventListener('change', () => {
        const val = this.sortSelect.value;
        if (val === 'price_asc') {
          this.state.sortBy = 'price';
          this.state.sortDirection = 'asc';
        } else if (val === 'price_desc') {
          this.state.sortBy = 'price';
          this.state.sortDirection = 'desc';
        } else if (val === 'departure_asc') {
          this.state.sortBy = 'departure';
          this.state.sortDirection = 'asc';
        } else if (val === 'departure_desc') {
          this.state.sortBy = 'departure';
          this.state.sortDirection = 'desc';
        } else if (val === 'duration_asc') {
          this.state.sortBy = 'duration';
          this.state.sortDirection = 'asc';
        }
        this.state.page = 1;
        this.fetchFlights();
      });
    }

    // Stops filter change
    this.stopsRadios.forEach(radio => {
      radio.addEventListener('change', () => {
        const val = radio.value;
        this.state.maxStops = val === 'all' ? null : parseInt(val, 10);
        this.state.page = 1;
        this.fetchFlights();
      });
    });

    // Price range apply button
    if (this.btnApplyPrice) {
      this.btnApplyPrice.addEventListener('click', () => {
        const minVal = parseFloat(this.minPriceInput?.value || '');
        const maxVal = parseFloat(this.maxPriceInput?.value || '');

        this.state.minPrice = !isNaN(minVal) && minVal >= 0 ? minVal : null;
        this.state.maxPrice = !isNaN(maxVal) && maxVal > 0 ? maxVal : null;

        if (this.state.minPrice !== null && this.state.maxPrice !== null && this.state.maxPrice < this.state.minPrice) {
          toast.warning(i18n.t('flights.priceRangeError'), i18n.t('flights.filterErrorTitle'));
          return;
        }

        this.state.page = 1;
        this.fetchFlights();
      });
    }

    // Reset filters
    if (this.btnResetFilters) {
      this.btnResetFilters.addEventListener('click', () => {
        this.resetFilters();
      });
    }

    // Voice announcement button
    if (this.btnSpeakResults) {
      this.btnSpeakResults.addEventListener('click', () => {
        if (this.lastAnnouncement) {
          speechService.speak(this.lastAnnouncement, { force: true, lang: this.speechLang() });
          toast.info(this.lastAnnouncement, i18n.t('flights.voiceAssistantTitle'));
        } else {
          toast.info(i18n.t('flights.nothingToAnnounce'), i18n.t('flights.voiceAssistantTitle'));
        }
      });
    }
  }

  async loadAirports() {
    try {
      this.airports = await http.get(API_CONFIG.ENDPOINTS.AIRPORTS);
      this.renderSummaryHeader();
    } catch {
      this.airports = [];
    }
  }

  async loadAirlines() {
    try {
      this.airlines = await http.get(API_CONFIG.ENDPOINTS.AIRLINES);
      this.renderAirlineFilters();
    } catch {
      this.airlines = [];
    }
  }

  renderAirlineFilters() {
    if (!this.airlineFiltersContainer) return;
    this.airlineFiltersContainer.innerHTML = '';

    const allLabel = document.createElement('label');
    allLabel.className = 'filter-checkbox-label';
    allLabel.innerHTML = `
      <input type="radio" name="airline-filter" value="all" checked />
      <span data-i18n="flights.allAirlines">${escapeHtml(i18n.t('flights.allAirlines'))}</span>
    `;
    allLabel.querySelector('input').addEventListener('change', () => {
      this.state.airlineId = null;
      this.state.page = 1;
      this.fetchFlights();
    });
    this.airlineFiltersContainer.appendChild(allLabel);

    this.airlines.forEach(airline => {
      const label = document.createElement('label');
      label.className = 'filter-checkbox-label';
      label.innerHTML = `
        <input type="radio" name="airline-filter" value="${airline.id}" />
        <span>${escapeHtml(airline.name)}</span>
      `;
      label.querySelector('input').addEventListener('change', () => {
        this.state.airlineId = airline.id;
        this.state.page = 1;
        this.fetchFlights();
      });
      this.airlineFiltersContainer.appendChild(label);
    });
  }

  renderSummaryHeader() {
    const originAirport = this.airports.find(a => a.id === this.state.departureAirportId);
    const destAirport = this.airports.find(a => a.id === this.state.arrivalAirportId);

    const originText = originAirport
      ? `${originAirport.city} (${originAirport.iataCode})`
      : this.searchParams.get('originCode') || i18n.t('flights.origin');

    const destText = destAirport
      ? `${destAirport.city} (${destAirport.iataCode})`
      : this.searchParams.get('destCode') || i18n.t('flights.destination');

    const isRound = this.state.tripType === 'roundtrip';

    if (this.summaryRouteEl) {
      this.summaryRouteEl.innerHTML = `
        <span>${escapeHtml(originText)}</span>
        <span class="summary-route-arrow" aria-hidden="true">${isRound ? '⇄' : '➔'}</span>
        <span>${escapeHtml(destText)}</span>
        <span style="font-size: 13px; font-weight: 600; color: ${isRound ? '#38bdf8' : '#94a3b8'}; margin-left: 10px; background: rgba(255,255,255,0.12); padding: 3px 12px; border-radius: 9999px;">
          ${escapeHtml(i18n.t(isRound ? 'search.tripRound' : 'search.tripOneWay'))}
        </span>
      `;
    }

    if (this.summaryDateEl) {
      if (isRound && this.state.returnDate) {
        this.summaryDateEl.textContent = `${this.formatDisplayDate(this.state.departureDate)} ➔ ${this.formatDisplayDate(this.state.returnDate)}`;
      } else {
        this.summaryDateEl.textContent = this.formatDisplayDate(this.state.departureDate);
      }
    }

    if (this.summaryPassengersEl) {
      const count = this.state.passengersCount;
      const word = i18n.t(count === 1 ? 'search.passengerSingle' : 'search.passengerPlural');
      this.summaryPassengersEl.textContent = `${count} ${word}`;
    }
  }

  populateModifyForm() {
    const origin = this.airports.find(a => a.id === this.state.departureAirportId);
    const dest = this.airports.find(a => a.id === this.state.arrivalAirportId);

    const formInstance = window.__flightSearchForm;
    if (formInstance) {
      formInstance.setTripType(this.state.tripType);

      if (origin) formInstance.originAutocomplete?.setAirport(origin);
      if (dest) formInstance.destAutocomplete?.setAirport(dest);

      if (formInstance.dateInput) {
        formInstance.dateInput.value = this.state.departureDate;
      }
      if (formInstance.returnDateInput && this.state.returnDate) {
        formInstance.returnDateInput.value = this.state.returnDate;
      }

      formInstance.passengers = this.state.passengersCount;
      formInstance.updateStepperState();
    }
  }

  async fetchFlights() {
    if (!this.hasRoute) {
      this.renderNoRoute();
      return;
    }

    this.renderSkeletons();

    try {
      const queryParams = new URLSearchParams({
        DepartureAirportId: this.state.departureAirportId,
        ArrivalAirportId: this.state.arrivalAirportId,
        DepartureDate: this.state.departureDate,
        PassengersCount: this.state.passengersCount,
        Page: this.state.page,
        PageSize: this.state.pageSize
      });

      if (this.state.airlineId !== null) queryParams.set('AirlineId', this.state.airlineId);
      if (this.state.maxStops !== null) queryParams.set('MaxStops', this.state.maxStops);
      if (this.state.minPrice !== null) queryParams.set('MinPrice', this.state.minPrice);
      if (this.state.maxPrice !== null) queryParams.set('MaxPrice', this.state.maxPrice);
      if (this.state.sortBy) queryParams.set('SortBy', this.state.sortBy);
      if (this.state.sortDirection) queryParams.set('SortDirection', this.state.sortDirection);

      const outboundResponse = await http.get(`${API_CONFIG.ENDPOINTS.FLIGHTS_SEARCH}?${queryParams.toString()}`);

      let returnResponse = null;
      if (this.state.tripType === 'roundtrip' && this.state.returnDate) {
        try {
          const retParams = new URLSearchParams({
            DepartureAirportId: this.state.arrivalAirportId,
            ArrivalAirportId: this.state.departureAirportId,
            DepartureDate: this.state.returnDate,
            PassengersCount: this.state.passengersCount,
            Page: 1,
            PageSize: 10
          });
          returnResponse = await http.get(`${API_CONFIG.ENDPOINTS.FLIGHTS_SEARCH}?${retParams.toString()}`);
        } catch {
          returnResponse = null;
        }
      }

      this.renderResults(outboundResponse, returnResponse);
    } catch (err) {
      this.renderError(err.message || '');
    }
  }

  // "10 / 34" when the list is cut short, otherwise just the count
  formatShownCount(shown, total) {
    return total > shown ? i18n.tf('flights.countOfTotal', { shown, total }) : String(shown);
  }

  renderResults(pagedResult, returnPagedResult, { announce = true } = {}) {
    if (!this.resultsContainer) return;
    this.lastResults = { outbound: pagedResult, inbound: returnPagedResult };
    this.lastErrorMessage = null;
    this.resultsContainer.innerHTML = '';

    const items = pagedResult?.items || [];
    const totalCount = pagedResult?.totalCount || 0;
    const isRound = this.state.tripType === 'roundtrip';
    const returnItems = returnPagedResult?.items || [];

    if (totalCount > 0) {
      if (this.resultsCountEl) {
        this.resultsCountEl.textContent = isRound
          ? i18n.tf('flights.countRound', {
              out: this.formatShownCount(items.length, totalCount),
              ret: this.formatShownCount(returnItems.length, returnPagedResult?.totalCount || 0)
            })
          : this.formatFlightCount(totalCount);
      }

      const prices = items.map(f => f.startingPrice ?? f.basePrice ?? 0).filter(p => p > 0);
      const minPrice = prices.length ? Math.min(...prices) : 0;
      this.lastAnnouncement = minPrice > 0
        ? i18n.tf('flights.announceWithPrice', { count: totalCount, price: Math.round(minPrice) })
        : i18n.tf('flights.announce', { count: totalCount });
    } else {
      if (this.resultsCountEl) {
        this.resultsCountEl.textContent = this.formatFlightCount(0);
      }
      this.lastAnnouncement = i18n.t('flights.announceNone');
    }

    if (announce && speechService.isEnabled() && this.lastAnnouncement) {
      speechService.speak(this.lastAnnouncement, { lang: this.speechLang() });
    }

    if (isRound) {
      // 1. Gediş Reysləri Header
      const origin = this.airports.find(a => a.id === this.state.departureAirportId);
      const dest = this.airports.find(a => a.id === this.state.arrivalAirportId);
      const originName = origin?.city || this.searchParams.get('originCode') || '—';
      const destName = dest?.city || this.searchParams.get('destCode') || '—';

      // Round-trip results are not paginated and each direction is booked on its own
      const roundTripNote = document.createElement('p');
      roundTripNote.style.cssText = 'margin:0 0 14px; font-size:13px; color:var(--color-text-muted);';
      roundTripNote.textContent = i18n.t('flights.roundTripNote');
      this.resultsContainer.appendChild(roundTripNote);

      const outBanner = document.createElement('div');
      outBanner.style.cssText = 'display:flex; align-items:center; justify-content:space-between; margin-bottom:14px; padding:12px 18px; background:linear-gradient(135deg, #f0f9ff 0%, #e0f2fe 100%); border:1px solid #bae6fd; border-radius:12px;';
      outBanner.innerHTML = `
        <span style="font-weight:700; color:#0369a1; font-size:15px;">${escapeHtml(i18n.tf('flights.outboundBanner', { from: originName, to: destName, date: this.formatDisplayDate(this.state.departureDate) }))}</span>
        <span style="font-size:12.5px; color:#0284c7; font-weight:700; background:#ffffff; padding:2px 10px; border-radius:9999px;">${escapeHtml(i18n.tf('flights.flightsBadge', { count: items.length }))}</span>
      `;
      this.resultsContainer.appendChild(outBanner);

      if (items.length === 0) {
        const empty = document.createElement('div');
        empty.className = 'empty-state';
        empty.style.padding = '20px';
        empty.innerHTML = `<p>${escapeHtml(i18n.t('flights.noOutbound'))}</p>`;
        this.resultsContainer.appendChild(empty);
      } else {
        items.forEach(flight => {
          const card = this.createFlightCard(flight, 'outbound');
          this.resultsContainer.appendChild(card);
        });
      }

      // 2. Qayıdış Reysləri Header
      const retBanner = document.createElement('div');
      retBanner.style.cssText = 'display:flex; align-items:center; justify-content:space-between; margin:28px 0 14px; padding:12px 18px; background:linear-gradient(135deg, #ecfdf5 0%, #d1fae5 100%); border:1px solid #a7f3d0; border-radius:12px;';
      retBanner.innerHTML = `
        <span style="font-weight:700; color:#047857; font-size:15px;">${escapeHtml(i18n.tf('flights.returnBanner', { from: destName, to: originName, date: this.formatDisplayDate(this.state.returnDate || this.state.departureDate) }))}</span>
        <span style="font-size:12.5px; color:#059669; font-weight:700; background:#ffffff; padding:2px 10px; border-radius:9999px;">${escapeHtml(i18n.tf('flights.flightsBadge', { count: returnItems.length }))}</span>
      `;
      this.resultsContainer.appendChild(retBanner);

      if (returnItems.length === 0) {
        const empty = document.createElement('div');
        empty.className = 'empty-state';
        empty.style.padding = '20px';
        empty.innerHTML = `<p>${escapeHtml(i18n.t('flights.noReturn'))}</p>`;
        this.resultsContainer.appendChild(empty);
      } else {
        returnItems.forEach(flight => {
          const card = this.createFlightCard(flight, 'return');
          this.resultsContainer.appendChild(card);
        });
      }

      if (this.paginationContainer) this.paginationContainer.innerHTML = '';
      return;
    }

    // Standard One-Way
    if (items.length === 0) {
      this.renderEmpty();
      if (this.paginationContainer) this.paginationContainer.innerHTML = '';
      return;
    }

    items.forEach(flight => {
      const card = this.createFlightCard(flight);
      this.resultsContainer.appendChild(card);
    });

    this.renderPagination(pagedResult);
  }

  createFlightCard(flight, segment = null) {
    const card = document.createElement('div');
    card.className = 'flight-card';

    const depTz = flight.departureAirport?.timezone;
    const arrTz = flight.arrivalAirport?.timezone;
    const lang = i18n.getLanguage();
    const depTimeStr = formatTimeInTimeZone(flight.departureTimeUtc, depTz);
    const arrTimeStr = formatTimeInTimeZone(flight.arrivalTimeUtc, arrTz);
    const depTzNote = getTimeZoneNote(depTz, lang);
    const arrTzNote = getTimeZoneNote(arrTz, lang);
    const durationStr = this.formatDuration(flight.durationMinutes || 0);

    const isDirect = (flight.stops || 0) === 0;
    const stopsText = isDirect
      ? i18n.t('popular.direct')
      : (flight.stops === 1 ? i18n.t('popular.stopsOne') : i18n.tf('popular.stopsMany', { count: flight.stops }));
    const stopsClass = isDirect ? 'stops-label' : 'stops-label has-stops';

    const seatsLeft = flight.availableSeatsCount || 0;
    const seatsHtml = seatsLeft <= 9
      ? `<div class="seats-warning">${escapeHtml(seatsLeft === 1 ? i18n.t('flights.seatsLeftOne') : i18n.tf('flights.seatsLeftFew', { count: seatsLeft }))}</div>`
      : `<div class="price-subtext" style="margin-bottom: var(--space-2);">${escapeHtml(i18n.tf('flights.seatsAvailable', { count: seatsLeft }))}</div>`;

    // Lowest seat price computed by the backend PricingService (standard economy seat,
    // last-minute demand included); the seat map adds window/aisle fees and class multipliers
    const singlePrice = flight.startingPrice ?? flight.basePrice ?? 0;
    const totalPrice = singlePrice * this.state.passengersCount;
    const priceDisplay = this.state.passengersCount > 1
      ? `${totalPrice.toFixed(2)} ₼`
      : `${singlePrice.toFixed(2)} ₼`;

    const priceSubtext = this.state.passengersCount > 1
      ? i18n.tf('flights.priceForPassengers', { price: singlePrice.toFixed(2), count: this.state.passengersCount })
      : i18n.t('flights.pricePerPerson');

    const isOutbound = segment === 'outbound';
    const segmentBadgeHtml = segment
      ? `<span style="background: ${isOutbound ? '#e0f2fe' : '#dcfce7'}; color: ${isOutbound ? '#0284c7' : '#15803d'}; font-size: 11.5px; font-weight: 700; padding: 2px 8px; border-radius: 9999px; margin-left: 8px;">${escapeHtml(i18n.t(isOutbound ? 'flights.segmentOutbound' : 'flights.segmentReturn'))}</span>`
      : '';

    card.innerHTML = `
      <div class="flight-card-inner">
        <div class="flight-card-main">
          <!-- Airline & Aircraft -->
          <div class="airline-meta">
            <span class="airline-logo-badge">${escapeHtml(flight.airline?.code || 'AIR')}</span>
            <span class="airline-name">${escapeHtml(flight.airline?.name || i18n.t('flights.airlineFallback'))}</span>
            <span class="aircraft-model">• ${escapeHtml(flight.flightNumber)} (${escapeHtml(flight.aircraftModel || '')})</span>
            ${segmentBadgeHtml}
          </div>

          <!-- Schedule -->
          <div class="schedule-grid">
            <div class="time-box">
              <span class="time-val">${depTimeStr}</span>
              <span class="airport-tz-note" style="font-size: 10.5px; color: var(--color-text-muted);">${escapeHtml(depTzNote)}</span>
              <span class="airport-iata">${escapeHtml(flight.departureAirport?.iataCode || 'DEP')}</span>
              <span class="airport-city-label">${escapeHtml(flight.departureAirport?.city || '')}</span>
            </div>

            <div class="route-timeline">
              <span class="duration-label">${durationStr}</span>
              <div class="timeline-track">
                <span class="timeline-plane" aria-hidden="true">✈</span>
              </div>
              <span class="${stopsClass}">${stopsText}</span>
            </div>

            <div class="time-box" style="text-align: right;">
              <span class="time-val">${arrTimeStr}</span>
              <span class="airport-tz-note" style="font-size: 10.5px; color: var(--color-text-muted);">${escapeHtml(arrTzNote)}</span>
              <span class="airport-iata">${escapeHtml(flight.arrivalAirport?.iataCode || 'ARR')}</span>
              <span class="airport-city-label">${escapeHtml(flight.arrivalAirport?.city || '')}</span>
            </div>
          </div>
        </div>

        <!-- Pricing & Action -->
        <div class="flight-card-pricing">
          <div class="price-box">
            ${seatsHtml}
            <span class="price-amount">${priceDisplay}</span>
            <span class="price-subtext">${escapeHtml(priceSubtext)}</span>
          </div>

          <a
            href="seatmap.html?flightId=${flight.id}&passengers=${this.state.passengersCount}"
            class="btn btn-primary btn-block"
            id="btn-select-seat-${flight.id}"
          >
            ${escapeHtml(i18n.t('flights.selectSeat'))}
          </a>
          <a
            href="tracking.html?flightId=${flight.id}"
            class="btn btn-ghost btn-sm btn-block"
            style="margin-top: 6px; font-size: 12px; color: var(--color-primary);"
            title="${escapeHtml(i18n.t('flights.trackTitle'))}"
          >
            ${escapeHtml(i18n.t('flights.track'))}
          </a>
        </div>
      </div>
    `;

    return card;
  }

  renderPagination(pagedResult) {
    if (!this.paginationContainer) return;
    this.paginationContainer.innerHTML = '';

    const totalPages = pagedResult.totalPages || 1;
    if (totalPages <= 1) return;

    const nav = document.createElement('nav');
    nav.className = 'pagination-wrapper';
    nav.setAttribute('aria-label', i18n.t('flights.pagesAria'));

    // Prev Button
    const prevBtn = document.createElement('button');
    prevBtn.type = 'button';
    prevBtn.className = 'pagination-btn';
    prevBtn.textContent = i18n.t('flights.prev');
    prevBtn.disabled = !pagedResult.hasPreviousPage;
    prevBtn.addEventListener('click', () => {
      if (this.state.page > 1) {
        this.state.page--;
        this.fetchFlights();
        window.scrollTo({ top: 0, behavior: 'smooth' });
      }
    });
    nav.appendChild(prevBtn);

    // Page Numbers
    for (let i = 1; i <= totalPages; i++) {
      const pageBtn = document.createElement('button');
      pageBtn.type = 'button';
      pageBtn.className = `pagination-btn ${i === this.state.page ? 'is-active' : ''}`;
      pageBtn.textContent = i;
      pageBtn.addEventListener('click', () => {
        if (this.state.page !== i) {
          this.state.page = i;
          this.fetchFlights();
          window.scrollTo({ top: 0, behavior: 'smooth' });
        }
      });
      nav.appendChild(pageBtn);
    }

    // Next Button
    const nextBtn = document.createElement('button');
    nextBtn.type = 'button';
    nextBtn.className = 'pagination-btn';
    nextBtn.textContent = i18n.t('flights.next');
    nextBtn.disabled = !pagedResult.hasNextPage;
    nextBtn.addEventListener('click', () => {
      if (this.state.page < totalPages) {
        this.state.page++;
        this.fetchFlights();
        window.scrollTo({ top: 0, behavior: 'smooth' });
      }
    });
    nav.appendChild(nextBtn);

    this.paginationContainer.appendChild(nav);
  }

  renderSkeletons() {
    if (!this.resultsContainer) return;
    this.lastResults = null;
    this.lastErrorMessage = null;
    this.resultsContainer.innerHTML = `
      <div class="skeleton-card">
        <div class="skeleton-line skeleton-title"></div>
        <div class="skeleton-line skeleton-body"></div>
        <div class="skeleton-line skeleton-btn"></div>
      </div>
      <div class="skeleton-card">
        <div class="skeleton-line skeleton-title"></div>
        <div class="skeleton-line skeleton-body"></div>
        <div class="skeleton-line skeleton-btn"></div>
      </div>
      <div class="skeleton-card">
        <div class="skeleton-line skeleton-title"></div>
        <div class="skeleton-line skeleton-body"></div>
        <div class="skeleton-line skeleton-btn"></div>
      </div>
    `;
    if (this.resultsCountEl) {
      this.resultsCountEl.textContent = i18n.t('flights.searching');
    }
  }

  renderEmpty() {
    this.resultsContainer.innerHTML = `
      <div class="results-state-card">
        <span class="state-icon" aria-hidden="true">✈️🔍</span>
        <h3 class="state-title">${escapeHtml(i18n.t('flights.emptyTitle'))}</h3>
        <p class="state-description">${escapeHtml(i18n.t('flights.emptyDesc'))}</p>
        <div style="display: flex; gap: var(--space-3); justify-content: center; flex-wrap: wrap;">
          <button type="button" class="btn btn-outline btn-sm" id="btn-next-day">
            ${escapeHtml(i18n.t('flights.nextDay'))}
          </button>
          <button type="button" class="btn btn-primary btn-sm" id="btn-empty-reset">
            ${escapeHtml(i18n.t('flights.resetFilters'))}
          </button>
        </div>
      </div>
    `;

    document.getElementById('btn-empty-reset')?.addEventListener('click', () => {
      this.resetFilters();
    });

    document.getElementById('btn-next-day')?.addEventListener('click', () => {
      this.shiftDate(1);
    });
  }

  renderNoRoute() {
    this.lastResults = null;
    this.lastErrorMessage = null;
    if (this.resultsCountEl) this.resultsCountEl.textContent = '';
    if (this.paginationContainer) this.paginationContainer.innerHTML = '';

    const buttons = POPULAR_ROUTES.map(r => `
      <button type="button" class="btn btn-outline btn-sm" data-route-to="${r.toCode}">
        ✈️ ${escapeHtml(i18n.t(r.labelKey))}
      </button>
    `).join('');

    this.resultsContainer.innerHTML = `
      <div class="results-state-card">
        <span class="state-icon" aria-hidden="true">🗺️</span>
        <h3 class="state-title">${escapeHtml(i18n.t('flights.noRouteTitle'))}</h3>
        <p class="state-description">${escapeHtml(i18n.t('flights.noRouteDesc'))}</p>
        <p class="state-description" style="margin-bottom: var(--space-3); font-weight: 600;">${escapeHtml(i18n.t('flights.popularRoutes'))}</p>
        <div style="display: flex; gap: var(--space-3); justify-content: center; flex-wrap: wrap;">
          ${buttons}
        </div>
      </div>
    `;

    this.resultsContainer.querySelectorAll('[data-route-to]').forEach(btn => {
      btn.addEventListener('click', () => this.openPopularRoute(btn.getAttribute('data-route-to')));
    });

    // Loaded once in the background so a click can open the cheapest day right away
    if (!this.routePricesPromise) this.routePricesPromise = this.loadRoutePrices();
  }

  async loadRoutePrices() {
    try {
      const params = new URLSearchParams({ from: 'GYD', to: POPULAR_ROUTES.map(r => r.toCode).join(',') });
      const res = await http.get(`${API_CONFIG.ENDPOINTS.ROUTE_PRICES}?${params.toString()}`);
      return Array.isArray(res) ? res : [];
    } catch (err) {
      console.warn('Popular route prices could not be loaded:', err);
      return [];
    }
  }

  async openPopularRoute(destCode) {
    const route = POPULAR_ROUTES.find(r => r.toCode === destCode);
    if (!route) return;

    this.resultsContainer.querySelectorAll('[data-route-to]').forEach(btn => { btn.disabled = true; });

    // Open the day of the cheapest flight; without price data fall back to tomorrow
    const prices = await (this.routePricesPromise || this.loadRoutePrices());
    const cheapest = prices.find(p => p.arrivalAirportIata === destCode);

    const params = new URLSearchParams({
      departureAirportId: '1',
      originCode: 'GYD',
      arrivalAirportId: String(route.toId),
      destCode,
      departureDate: cheapest?.departureDateLocal || getTomorrowBakuDate(),
      passengersCount: String(this.state.passengersCount),
      tripType: 'oneway'
    });

    window.location.href = `flights.html?${params.toString()}`;
  }

  shiftDate(days) {
    const cur = new Date(this.state.departureDate + 'T00:00:00');
    cur.setDate(cur.getDate() + days);
    this.state.departureDate = this.formatDate(cur);
    this.state.page = 1;
    this.renderSummaryHeader();
    this.populateModifyForm();
    this.fetchFlights();
  }

  formatDate(d) {
    const year = d.getFullYear();
    const month = String(d.getMonth() + 1).padStart(2, '0');
    const day = String(d.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  renderError(msg) {
    this.lastResults = null;
    this.lastErrorMessage = msg || '';
    if (this.resultsCountEl) {
      this.resultsCountEl.textContent = i18n.t('flights.loadErrorCount');
    }
    if (this.airlineFiltersContainer && (!this.airlines || !this.airlines.length)) {
      this.airlineFiltersContainer.innerHTML = `<span style="font-size: var(--text-xs); color: var(--color-text-muted);" data-i18n="flights.dataNotLoaded">${escapeHtml(i18n.t('flights.dataNotLoaded'))}</span>`;
    }

    this.resultsContainer.innerHTML = `
      <div class="results-state-card">
        <span class="state-icon" aria-hidden="true">⚠️</span>
        <h3 class="state-title">${escapeHtml(i18n.t('flights.loadErrorTitle'))}</h3>
        <p class="state-description">${escapeHtml(msg || i18n.t('flights.loadErrorDefault'))}</p>
        <button type="button" class="btn btn-primary" id="btn-retry-fetch">
          ${escapeHtml(i18n.t('flights.retry'))}
        </button>
      </div>
    `;

    document.getElementById('btn-retry-fetch')?.addEventListener('click', () => {
      this.fetchFlights();
    });
  }

  resetFilters() {
    this.state.airlineId = null;
    this.state.maxStops = null;
    this.state.minPrice = null;
    this.state.maxPrice = null;
    this.state.page = 1;

    // Reset controls
    if (this.minPriceInput) this.minPriceInput.value = '';
    if (this.maxPriceInput) this.maxPriceInput.value = '';

    const allAirlineRadio = document.querySelector('input[name="airline-filter"][value="all"]');
    if (allAirlineRadio) allAirlineRadio.checked = true;

    const allStopsRadio = document.querySelector('input[name="stops-filter"][value="all"]');
    if (allStopsRadio) allStopsRadio.checked = true;

    this.fetchFlights();
  }

  formatTime(date) {
    return formatTimeInTimeZone(date, 'Asia/Baku');
  }

  /**
   * Formats a YYYY-MM-DD calendar date as "7 Dekabr 2026" / "7 December 2026" in the selected language.
   * The date is read as noon UTC with a UTC+0 zone, so the calendar day never shifts.
   */
  formatDisplayDate(dateStr) {
    if (!dateStr || !/^\d{4}-\d{2}-\d{2}$/.test(dateStr)) return dateStr || '';
    return formatDateInTimeZone(`${dateStr}T12:00:00Z`, 'UTC', i18n.getLanguage());
  }

  formatFlightCount(count) {
    return count === 1 ? i18n.t('flights.countOne') : i18n.tf('flights.countMany', { count });
  }

  formatDuration(totalMinutes) {
    const hours = Math.floor(totalMinutes / 60);
    const mins = totalMinutes % 60;
    if (hours === 0) return i18n.tf('flights.durationMinutes', { m: mins });
    if (mins === 0) return i18n.tf('flights.durationHours', { h: hours });
    return i18n.tf('popular.duration', { h: hours, m: mins });
  }

  getDefaultDate() {
    const now = new Date();
    const y = now.getFullYear();
    const m = String(now.getMonth() + 1).padStart(2, '0');
    const d = String(now.getDate()).padStart(2, '0');
    return `${y}-${m}-${d}`;
  }
}

// Tomorrow as YYYY-MM-DD in Asia/Baku (flight dates are local to Baku)
function getTomorrowBakuDate() {
  return new Intl.DateTimeFormat('en-CA', {
    timeZone: 'Asia/Baku',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit'
  }).format(new Date(Date.now() + 86400000));
}

function escapeHtml(str) {
  if (!str) return '';
  return String(str)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

// Bootstrap on DOM ready
document.addEventListener('DOMContentLoaded', () => {
  new FlightResultsApp();
});
