/**
 * SkyReserve - Flight Search Form Controller
 * Coordinates airport autocomplete, swap button, date picker boundaries, passenger stepper,
 * and search validation.
 */

import { AirportAutocomplete } from './autocomplete.js';
import { toast } from './toast.js';

export class FlightSearchForm {
  constructor(formSelector = '#flight-search-form') {
    this.form = document.querySelector(formSelector);
    if (!this.form) return;

    this.init();
  }

  init() {
    this.setupAutocompletes();
    this.setupSwapButton();
    this.setupDatePicker();
    this.setupPassengerStepper();
    this.setupFormSubmit();
  }

  setupAutocompletes() {
    const originInput = this.form.querySelector('#origin-input');
    const originId = this.form.querySelector('#origin-id');
    const destInput = this.form.querySelector('#dest-input');
    const destId = this.form.querySelector('#dest-id');

    if (originInput && originId) {
      this.originAutocomplete = new AirportAutocomplete(originInput, originId, {
        onSelect: () => this.clearFieldError('origin-error')
      });
    }

    if (destInput && destId) {
      this.destAutocomplete = new AirportAutocomplete(destInput, destId, {
        onSelect: () => this.clearFieldError('dest-error')
      });
    }
  }

  setupSwapButton() {
    const swapBtn = this.form.querySelector('#btn-swap-airports');
    if (!swapBtn) return;

    swapBtn.addEventListener('click', (e) => {
      e.preventDefault();
      const originAirport = this.originAutocomplete.getAirport();
      const destAirport = this.destAutocomplete.getAirport();

      // Animate button
      swapBtn.style.transform = 'rotate(180deg)';
      setTimeout(() => {
        swapBtn.style.transform = '';
      }, 300);

      // Swap selected airports
      this.originAutocomplete.setAirport(destAirport);
      this.destAutocomplete.setAirport(originAirport);
    });
  }

  setupDatePicker() {
    this.dateInput = this.form.querySelector('#departure-date');
    if (!this.dateInput) return;

    // Minimum date is today in local time
    const now = new Date();
    const todayStr = this.formatDate(now);
    this.dateInput.min = todayStr;

    // Default to today if empty
    if (!this.dateInput.value) {
      this.dateInput.value = todayStr;
    }

    this.dateInput.addEventListener('change', () => {
      this.clearFieldError('date-error');
    });
  }

  setupPassengerStepper() {
    this.minusBtn = this.form.querySelector('#btn-passenger-minus');
    this.plusBtn = this.form.querySelector('#btn-passenger-plus');
    this.displayEl = this.form.querySelector('#passenger-display');
    this.hiddenCountEl = this.form.querySelector('#passenger-count');

    this.passengers = parseInt(this.hiddenCountEl?.value || '1', 10);
    this.updateStepperState();

    if (this.minusBtn) {
      this.minusBtn.addEventListener('click', (e) => {
        e.preventDefault();
        if (this.passengers > 1) {
          this.passengers--;
          this.updateStepperState();
        }
      });
    }

    if (this.plusBtn) {
      this.plusBtn.addEventListener('click', (e) => {
        e.preventDefault();
        if (this.passengers < 9) {
          this.passengers++;
          this.updateStepperState();
        }
      });
    }
  }

  updateStepperState() {
    if (this.displayEl) {
      this.displayEl.textContent = `${this.passengers} sərnişin`;
    }
    if (this.hiddenCountEl) {
      this.hiddenCountEl.value = this.passengers;
    }
    if (this.minusBtn) {
      this.minusBtn.disabled = this.passengers <= 1;
    }
    if (this.plusBtn) {
      this.plusBtn.disabled = this.passengers >= 9;
    }
  }

  setupFormSubmit() {
    this.form.addEventListener('submit', (e) => {
      e.preventDefault();

      let hasError = false;
      const originAirport = this.originAutocomplete?.getAirport();
      const destAirport = this.destAutocomplete?.getAirport();
      const dateVal = this.dateInput?.value;
      const passengersCount = this.passengers;

      // 1. Origin validation
      if (!originAirport) {
        this.showFieldError('origin-error', 'Çıxış aeroportunu seçin');
        hasError = true;
      }

      // 2. Destination validation
      if (!destAirport) {
        this.showFieldError('dest-error', 'Təyinat aeroportunu seçin');
        hasError = true;
      }

      // 3. Same airport validation
      if (originAirport && destAirport && originAirport.id === destAirport.id) {
        this.showFieldError('dest-error', 'Çıxış və təyinat aeroportu eyni ola bilməz');
        hasError = true;
      }

      // 4. Date validation
      if (!dateVal) {
        this.showFieldError('date-error', 'Uçuş tarixini seçin');
        hasError = true;
      } else {
        const selected = new Date(dateVal + 'T00:00:00');
        const today = new Date();
        today.setHours(0, 0, 0, 0);
        if (selected < today) {
          this.showFieldError('date-error', 'Uçuş tarixi keçmiş ola bilməz');
          hasError = true;
        }
      }

      if (hasError) {
        toast.error('Zəhmət olmasa axtarış məlumatlarını düzgün doldurun.', 'Axtarış xətası');
        return;
      }

      // Build search URL and navigate to flights.html
      const params = new URLSearchParams({
        departureAirportId: originAirport.id,
        originCode: originAirport.iataCode,
        originCity: originAirport.city,
        arrivalAirportId: destAirport.id,
        destCode: destAirport.iataCode,
        destCity: destAirport.city,
        departureDate: dateVal,
        passengersCount: passengersCount
      });

      window.location.href = `flights.html?${params.toString()}`;
    });
  }

  showFieldError(errorId, message) {
    const errorEl = document.getElementById(errorId);
    if (errorEl) {
      errorEl.textContent = message;
      errorEl.classList.add('is-visible');
    }
  }

  clearFieldError(errorId) {
    const errorEl = document.getElementById(errorId);
    if (errorEl) {
      errorEl.textContent = '';
      errorEl.classList.remove('is-visible');
    }
  }

  formatDate(d) {
    const year = d.getFullYear();
    const month = String(d.getMonth() + 1).padStart(2, '0');
    const day = String(d.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }
}

export function initFlightSearchForm(formSelector = '#flight-search-form') {
  return new FlightSearchForm(formSelector);
}
