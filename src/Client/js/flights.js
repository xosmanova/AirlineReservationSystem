/**
 * SkyReserve - Flight Results Controller
 * Fetches, filters, sorts, and renders flight search results from .NET Web API.
 */

import { http } from './api/http.js';
import { API_CONFIG } from './api/config.js';
import { initNavbar } from './components/navbar.js';
import { initFlightSearchForm } from './components/search-form.js';
import { toast } from './components/toast.js';
import { speechService } from './utils/speechSynthesis.js';

class FlightResultsApp {
  constructor() {
    this.searchParams = new URLSearchParams(window.location.search);
    this.state = {
      departureAirportId: parseInt(this.searchParams.get('departureAirportId') || '1', 10),
      arrivalAirportId: parseInt(this.searchParams.get('arrivalAirportId') || '2', 10),
      departureDate: this.searchParams.get('departureDate') || this.getDefaultDate(),
      passengersCount: parseInt(this.searchParams.get('passengersCount') || '1', 10),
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
    this.init();
  }

  async init() {
    initNavbar('#navbar-container');
    initFlightSearchForm('#modify-search-form');

    this.bindDOM();
    this.renderSummaryHeader();
    this.setupEventListeners();

    await Promise.all([this.loadAirlines(), this.loadAirports()]);
    this.populateModifyForm();
    await this.fetchFlights();
  }

  bindDOM() {
    this.summaryRouteEl = document.getElementById('summary-route');
    this.summaryDateEl = document.getElementById('summary-date');
    this.summaryPassengersEl = document.getElementById('summary-passengers');
    this.btnToggleModify = document.getElementById('btn-toggle-modify');
    this.modifySearchWrapper = document.getElementById('modify-search-wrapper');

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

  setupEventListeners() {
    // Modify search dropdown toggle
    if (this.btnToggleModify && this.modifySearchWrapper) {
      this.btnToggleModify.addEventListener('click', () => {
        const isOpen = this.modifySearchWrapper.classList.toggle('is-open');
        this.btnToggleModify.textContent = isOpen ? '✕ Bağla' : '✏️ Axtarışı dəyiş';
      });
    }

    // Mobile filter sidebar toggle
    if (this.btnToggleMobileFilters && this.filtersSidebar) {
      this.btnToggleMobileFilters.addEventListener('click', () => {
        const isOpen = this.filtersSidebar.classList.toggle('is-open');
        this.btnToggleMobileFilters.textContent = isOpen ? '✕ Filtrləri gizlət' : '⚙️ Filtrləri göstər';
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
          toast.warning('Maksimum qiymət minimum qiymətdən az ola bilməz.', 'Filtr xətası');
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
          speechService.speak(this.lastAnnouncement, { force: true });
          toast.info(this.lastAnnouncement, 'Səsli Köməkçi');
        } else {
          toast.info('Səsləndiriləcək məlumat yoxdur.', 'Səsli Köməkçi');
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
      <span>Bütün aviaşirkətlər</span>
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
      : this.searchParams.get('originCode') || 'Çıxış';

    const destText = destAirport
      ? `${destAirport.city} (${destAirport.iataCode})`
      : this.searchParams.get('destCode') || 'Təyinat';

    if (this.summaryRouteEl) {
      this.summaryRouteEl.innerHTML = `
        <span>${escapeHtml(originText)}</span>
        <span class="summary-route-arrow" aria-hidden="true">➔</span>
        <span>${escapeHtml(destText)}</span>
      `;
    }

    if (this.summaryDateEl) {
      this.summaryDateEl.textContent = this.formatDisplayDate(this.state.departureDate);
    }

    if (this.summaryPassengersEl) {
      this.summaryPassengersEl.textContent = `${this.state.passengersCount} sərnişin`;
    }
  }

  populateModifyForm() {
    const originInput = document.querySelector('#modify-search-form #origin-input');
    const originId = document.querySelector('#modify-search-form #origin-id');
    const destInput = document.querySelector('#modify-search-form #dest-input');
    const destId = document.querySelector('#modify-search-form #dest-id');
    const dateInput = document.querySelector('#modify-search-form #departure-date');
    const countInput = document.querySelector('#modify-search-form #passenger-count');
    const countDisplay = document.querySelector('#modify-search-form #passenger-display');

    const origin = this.airports.find(a => a.id === this.state.departureAirportId);
    const dest = this.airports.find(a => a.id === this.state.arrivalAirportId);

    if (origin && originInput && originId) {
      originInput.value = `${origin.city} (${origin.iataCode})`;
      originId.value = origin.id;
    }
    if (dest && destInput && destId) {
      destInput.value = `${dest.city} (${dest.iataCode})`;
      destId.value = dest.id;
    }
    if (dateInput) {
      dateInput.value = this.state.departureDate;
    }
    if (countInput && countDisplay) {
      countInput.value = this.state.passengersCount;
      countDisplay.textContent = `${this.state.passengersCount} sərnişin`;
    }
  }

  async fetchFlights() {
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

      if (this.state.airlineId !== null) {
        queryParams.set('AirlineId', this.state.airlineId);
      }
      if (this.state.maxStops !== null) {
        queryParams.set('MaxStops', this.state.maxStops);
      }
      if (this.state.minPrice !== null) {
        queryParams.set('MinPrice', this.state.minPrice);
      }
      if (this.state.maxPrice !== null) {
        queryParams.set('MaxPrice', this.state.maxPrice);
      }
      if (this.state.sortBy) {
        queryParams.set('SortBy', this.state.sortBy);
      }
      if (this.state.sortDirection) {
        queryParams.set('SortDirection', this.state.sortDirection);
      }

      const response = await http.get(`${API_CONFIG.ENDPOINTS.FLIGHTS_SEARCH}?${queryParams.toString()}`);
      this.renderResults(response);
    } catch (err) {
      this.renderError(err.message || 'Uçuşları yükləmək mümkün olmadı.');
    }
  }

  renderResults(pagedResult) {
    if (!this.resultsContainer) return;
    this.resultsContainer.innerHTML = '';

    const items = pagedResult?.items || [];
    const totalCount = pagedResult?.totalCount || 0;

    // Update count display and prepare voice announcement
    if (totalCount > 0) {
      const fromItem = (this.state.page - 1) * this.state.pageSize + 1;
      const toItem = Math.min(this.state.page * this.state.pageSize, totalCount);
      if (this.resultsCountEl) {
        this.resultsCountEl.textContent = `${totalCount} reys tapıldı (Göstərilir: ${fromItem}–${toItem})`;
      }

      // Calculate lowest price for speech announcement
      const prices = items.map(f => f.economyPrice || f.basePrice || 0).filter(p => p > 0);
      const minPrice = prices.length ? Math.min(...prices) : 0;
      this.lastAnnouncement = minPrice > 0
        ? `${totalCount} uçuş tapıldı. Ən ucuz bilet ${Math.round(minPrice)} manatdır.`
        : `${totalCount} uçuş tapıldı.`;
    } else {
      if (this.resultsCountEl) {
        this.resultsCountEl.textContent = '0 reys tapıldı';
      }
      this.lastAnnouncement = 'Axtarışınıza uyğun heç bir uçuş tapılmadı.';
    }

    // Automatically announce via TTS if voice assistant is active
    if (speechService.isEnabled() && this.lastAnnouncement) {
      speechService.speak(this.lastAnnouncement);
    }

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

  createFlightCard(flight) {
    const card = document.createElement('div');
    card.className = 'flight-card';

    const depDate = new Date(flight.departureTimeUtc);
    const arrDate = new Date(flight.arrivalTimeUtc);

    const depTimeStr = this.formatTime(depDate);
    const arrTimeStr = this.formatTime(arrDate);
    const durationStr = this.formatDuration(flight.durationMinutes || 0);

    const isDirect = (flight.stops || 0) === 0;
    const stopsText = isDirect ? 'Birbaşa' : `${flight.stops} dayanacaq`;
    const stopsClass = isDirect ? 'stops-label' : 'stops-label has-stops';

    const seatsLeft = flight.availableSeatsCount || 0;
    const seatsHtml = seatsLeft <= 9
      ? `<div class="seats-warning">⚠️ Yalnız ${seatsLeft} yer qalıb!</div>`
      : `<div class="price-subtext" style="margin-bottom: var(--space-2);">${seatsLeft} yer mövcuddur</div>`;

    const singlePrice = flight.basePrice || 0;
    const totalPrice = singlePrice * this.state.passengersCount;
    const priceDisplay = this.state.passengersCount > 1
      ? `${totalPrice.toFixed(2)} ₼`
      : `${singlePrice.toFixed(2)} ₼`;

    const priceSubtext = this.state.passengersCount > 1
      ? `${singlePrice.toFixed(2)} ₼ × ${this.state.passengersCount} sərnişin`
      : 'adam başına';

    card.innerHTML = `
      <div class="flight-card-inner">
        <div class="flight-card-main">
          <!-- Airline & Aircraft -->
          <div class="airline-meta">
            <span class="airline-logo-badge">${escapeHtml(flight.airline?.code || 'AIR')}</span>
            <span class="airline-name">${escapeHtml(flight.airline?.name || 'Aviaşirkət')}</span>
            <span class="aircraft-model">• ${escapeHtml(flight.flightNumber)} (${escapeHtml(flight.aircraftModel || '')})</span>
          </div>

          <!-- Schedule -->
          <div class="schedule-grid">
            <div class="time-box">
              <span class="time-val">${depTimeStr}</span>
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
            <span class="price-subtext">${priceSubtext}</span>
          </div>

          <a
            href="seatmap.html?flightId=${flight.id}&passengers=${this.state.passengersCount}"
            class="btn btn-primary btn-block"
            id="btn-select-seat-${flight.id}"
          >
            Oturacaq seç ➔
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
    nav.setAttribute('aria-label', 'Nəticə səhifələri');

    // Prev Button
    const prevBtn = document.createElement('button');
    prevBtn.type = 'button';
    prevBtn.className = 'pagination-btn';
    prevBtn.textContent = '← Əvvəlki';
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
    nextBtn.textContent = 'Növbəti →';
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
      this.resultsCountEl.textContent = 'Uçuşlar axtarılır...';
    }
  }

  renderEmpty() {
    this.resultsContainer.innerHTML = `
      <div class="results-state-card">
        <span class="state-icon" aria-hidden="true">✈️🔍</span>
        <h3 class="state-title">Uyğun uçuş tapılmadı</h3>
        <p class="state-description">
          Göstərilən marşrut, tarix və ya filtrlər üzrə hazırda aktiv reys yoxdur.
          Zəhmət olmasa uçuş tarixini dəyişin və ya filtrləri sıfırlayın.
        </p>
        <div style="display: flex; gap: var(--space-3); justify-content: center; flex-wrap: wrap;">
          <button type="button" class="btn btn-outline btn-sm" id="btn-next-day">
            Növbəti günə bax (+1 gün) ➔
          </button>
          <button type="button" class="btn btn-primary btn-sm" id="btn-empty-reset">
            Filtrləri sıfırla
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
    if (this.resultsCountEl) {
      this.resultsCountEl.textContent = 'Reysləri yükləmək mümkün olmadı';
    }
    if (this.airlineFiltersContainer && (!this.airlines || !this.airlines.length)) {
      this.airlineFiltersContainer.innerHTML = '<span style="font-size: var(--text-xs); color: var(--color-text-muted);">Məlumat yüklənmədi</span>';
    }

    this.resultsContainer.innerHTML = `
      <div class="results-state-card">
        <span class="state-icon" aria-hidden="true">⚠️</span>
        <h3 class="state-title">Uçuşları yükləmək mümkün olmadı</h3>
        <p class="state-description">${escapeHtml(msg)}</p>
        <button type="button" class="btn btn-primary" id="btn-retry-fetch">
          Yenidən cəhd et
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
    return new Intl.DateTimeFormat('az-AZ', {
      hour: '2-digit',
      minute: '2-digit',
      timeZone: 'Asia/Baku',
      hour12: false
    }).format(date);
  }

  formatDisplayDate(dateStr) {
    if (!dateStr) return '';
    const parts = dateStr.split('-');
    if (parts.length !== 3) return dateStr;
    const months = [
      'Yanvar', 'Fevral', 'Mart', 'Aprel', 'May', 'İyun',
      'İyul', 'Avqust', 'Sentyabr', 'Oktyabr', 'Noyabr', 'Dekabr'
    ];
    const day = parseInt(parts[2], 10);
    const monthIndex = parseInt(parts[1], 10) - 1;
    const month = months[monthIndex] || parts[1];
    const year = parts[0];
    return `${day} ${month} ${year}`;
  }

  formatDuration(totalMinutes) {
    const hours = Math.floor(totalMinutes / 60);
    const mins = totalMinutes % 60;
    if (hours === 0) return `${mins} dəq`;
    if (mins === 0) return `${hours} saat`;
    return `${hours}s ${mins}d`;
  }

  getDefaultDate() {
    const now = new Date();
    const y = now.getFullYear();
    const m = String(now.getMonth() + 1).padStart(2, '0');
    const d = String(now.getDate()).padStart(2, '0');
    return `${y}-${m}-${d}`;
  }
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
