/**
 * SkyReserve - Flight Search Form Controller
 * Coordinates airport autocomplete, swap button, date picker boundaries, passenger stepper,
 * search validation, and voice input integration (Day 25 / F2).
 * Conforms to taste-skill and web-conventions standards.
 * Pure Vanilla ES6+ - Zero external dependencies.
 */

import { AirportAutocomplete } from './autocomplete.js';
import { toast } from './toast.js';
import { speechRecognition, SpeechRecognitionService, SPEECH_LANGUAGES } from '../utils/speechRecognition.js';
import { matchAirport } from '../utils/cityMatcher.js';
import { parseSpokenDate } from '../utils/dateParser.js';
import { parsePassengerCount } from '../utils/numberParser.js';
import { parseVoiceSearchQuery } from '../utils/voiceQueryParser.js';

export class FlightSearchForm {
  constructor(formSelector = '#flight-search-form') {
    this.form = document.querySelector(formSelector);
    if (!this.form) return;

    // Retain instance reference on form element for testing / verification
    this.form.__flightSearchForm = this;
    window.__flightSearchForm = this;

    this.init();
  }

  init() {
    this.setupAutocompletes();
    this.setupSwapButton();
    this.setupDatePicker();
    this.setupPassengerStepper();
    this.setupFormSubmit();
    this.setupVoiceSearch();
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
      const originAirport = this.originAutocomplete?.getAirport();
      const destAirport = this.destAutocomplete?.getAirport();

      // Animate button
      swapBtn.style.transform = 'rotate(180deg)';
      setTimeout(() => {
        swapBtn.style.transform = '';
      }, 300);

      // Swap selected airports
      this.originAutocomplete?.setAirport(destAirport);
      this.destAutocomplete?.setAirport(originAirport);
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

  /* ==========================================================================
     Voice Recognition Integration (Operations 3 & 4)
     ========================================================================== */

  setupVoiceSearch() {
    // 1. Voice overlay elements
    this.overlay = document.getElementById('voice-overlay');
    this.statusEl = document.getElementById('voice-status');
    this.transcriptEl = document.getElementById('voice-transcript');
    this.cancelBtn = document.getElementById('btn-voice-cancel');

    // 2. Buttons
    this.globalVoiceBtn = document.getElementById('btn-voice-search');
    this.btnLangAz = document.getElementById('btn-lang-az');
    this.btnLangEn = document.getElementById('btn-lang-en');

    this.micOrigin = document.getElementById('btn-mic-origin');
    this.micDest = document.getElementById('btn-mic-dest');
    this.micDate = document.getElementById('btn-mic-date');
    this.micPassengers = document.getElementById('btn-mic-passengers');

    // Language switcher
    if (this.btnLangAz && this.btnLangEn) {
      this.btnLangAz.addEventListener('click', () => this.switchVoiceLanguage('az-AZ'));
      this.btnLangEn.addEventListener('click', () => this.switchVoiceLanguage('en-US'));
    }

    // Overlay cancel button
    if (this.cancelBtn) {
      this.cancelBtn.addEventListener('click', () => {
        speechRecognition.abort();
        this.hideVoiceOverlay();
      });
    }

    // Check browser speech recognition support
    const supported = SpeechRecognitionService.isSupported();

    // Setup global natural query voice search button
    if (this.globalVoiceBtn) {
      this.globalVoiceBtn.addEventListener('click', () => {
        if (!supported) {
          toast.warning('Brauzeriniz Web Speech API dəstəkləmir. Google Chrome və ya Microsoft Edge tövsiyə olunur.', 'Səs Dəstəyi');
          return;
        }
        this.startGlobalVoiceSearch();
      });
    }

    // Setup field-specific mic buttons
    this.setupFieldMic(this.micOrigin, 'origin', 'Çıxış şəhərini deyin (məs: "Bakı")...');
    this.setupFieldMic(this.micDest, 'dest', 'Təyinat şəhərini deyin (məs: "İstanbul")...');
    this.setupFieldMic(this.micDate, 'date', 'Uçuş tarixini deyin (məs: "sabah", "15 dekabr")...');
    this.setupFieldMic(this.micPassengers, 'passengers', 'Sərnişin sayını deyin (məs: "iki nəfər")...');
  }

  switchVoiceLanguage(lang) {
    speechRecognition.setLanguage(lang);
    if (lang === 'az-AZ') {
      this.btnLangAz?.classList.add('active');
      this.btnLangEn?.classList.remove('active');
      const label = document.getElementById('voice-btn-label');
      if (label) label.textContent = 'Səslə axtar ("Bakıdan İstanbula sabah 2 nəfər")';
    } else {
      this.btnLangAz?.classList.remove('active');
      this.btnLangEn?.classList.add('active');
      const label = document.getElementById('voice-btn-label');
      if (label) label.textContent = 'Voice search ("From Baku to Istanbul tomorrow 2 people")';
    }
  }

  startGlobalVoiceSearch() {
    if (speechRecognition.isListening) {
      speechRecognition.stop();
      this.hideVoiceOverlay();
      return;
    }

    const isAz = speechRecognition.getLanguage() === 'az-AZ';
    const statusText = isAz ? 'Dinləyirəm...' : 'Listening...';
    const placeholder = isAz
      ? 'Danışın... (Məs: "Bakıdan İstanbula sabah iki nəfər")'
      : 'Speak now... (e.g. "From Baku to Istanbul tomorrow two passengers")';

    this.showVoiceOverlay(statusText, placeholder);
    this.globalVoiceBtn?.classList.add('is-listening');

    speechRecognition.start({
      onStart: () => {
        this.showVoiceOverlay(statusText, placeholder);
        this.globalVoiceBtn?.classList.add('is-listening');
      },
      onResult: ({ transcript, isFinal }) => {
        this.updateVoiceOverlayTranscript(transcript);

        if (isFinal) {
          this.hideVoiceOverlay();
          this.globalVoiceBtn?.classList.remove('is-listening');
          this.applyVoiceQuery(transcript);
        }
      },
      onError: (errMsg) => {
        this.hideVoiceOverlay();
        this.globalVoiceBtn?.classList.remove('is-listening');
        toast.error(errMsg, 'Səs tanıma xətası');
      },
      onEnd: () => {
        this.hideVoiceOverlay();
        this.globalVoiceBtn?.classList.remove('is-listening');
      }
    });
  }

  setupFieldMic(buttonEl, fieldType, promptText) {
    if (!buttonEl) return;

    buttonEl.addEventListener('click', (e) => {
      e.preventDefault();
      e.stopPropagation();

      if (!SpeechRecognitionService.isSupported()) {
        toast.warning('Brauzeriniz Web Speech API dəstəkləmir. Google Chrome və ya Microsoft Edge tövsiyə olunur.', 'Səs Dəstəyi');
        return;
      }

      if (speechRecognition.isListening) {
        speechRecognition.stop();
        this.hideVoiceOverlay();
        return;
      }

      buttonEl.classList.add('is-listening');
      this.showVoiceOverlay('Sahə üçün səs qəbulu...', promptText);

      speechRecognition.start({
        onStart: () => {
          buttonEl.classList.add('is-listening');
          this.showVoiceOverlay('Sahə üçün səs qəbulu...', promptText);
        },
        onResult: ({ transcript, isFinal }) => {
          this.updateVoiceOverlayTranscript(transcript);

          if (isFinal) {
            this.hideVoiceOverlay();
            buttonEl.classList.remove('is-listening');
            this.applyFieldVoiceInput(fieldType, transcript);
          }
        },
        onError: (errMsg) => {
          this.hideVoiceOverlay();
          buttonEl.classList.remove('is-listening');
          toast.error(errMsg, 'Səs tanıma xətası');
        },
        onEnd: () => {
          this.hideVoiceOverlay();
          buttonEl.classList.remove('is-listening');
        }
      });
    });
  }

  applyFieldVoiceInput(fieldType, transcript) {
    if (!transcript) return;

    switch (fieldType) {
      case 'origin': {
        const airport = matchAirport(transcript);
        if (airport) {
          this.originAutocomplete?.setAirport(airport);
          this.clearFieldError('origin-error');
          const input = this.form.querySelector('#origin-input');
          if (input) this.flashField(input);
          toast.success(`Çıxış aeroportu təyin edildi: ${airport.city} (${airport.iataCode})`, 'Səs qəbulu');
        } else {
          toast.warning(`"${transcript}" üçün aeroport tapılmadı. Zəhmət olmasa şəhər adını aydın deyin.`, 'Səs qəbulu');
        }
        break;
      }

      case 'dest': {
        const airport = matchAirport(transcript);
        if (airport) {
          this.destAutocomplete?.setAirport(airport);
          this.clearFieldError('dest-error');
          const input = this.form.querySelector('#dest-input');
          if (input) this.flashField(input);
          toast.success(`Təyinat aeroportu təyin edildi: ${airport.city} (${airport.iataCode})`, 'Səs qəbulu');
        } else {
          toast.warning(`"${transcript}" üçün aeroport tapılmadı. Zəhmət olmasa şəhər adını aydın deyin.`, 'Səs qəbulu');
        }
        break;
      }

      case 'date': {
        const date = parseSpokenDate(transcript);
        if (date && this.dateInput) {
          this.dateInput.value = date;
          this.clearFieldError('date-error');
          this.flashField(this.dateInput);
          toast.success(`Uçuş tarixi təyin edildi: ${date}`, 'Səs qəbulu');
        } else {
          toast.warning(`"${transcript}" cümləsindən tarix anlaşıla bilmədi (Məs: "sabah", "15 dekabr").`, 'Səs qəbulu');
        }
        break;
      }

      case 'passengers': {
        const count = parsePassengerCount(transcript);
        if (count && count >= 1 && count <= 9) {
          this.passengers = count;
          this.updateStepperState();
          if (this.displayEl) this.flashField(this.displayEl);
          toast.success(`Sərnişin sayı təyin edildi: ${count} nəfər`, 'Səs qəbulu');
        } else {
          toast.warning(`"${transcript}" üçün etibarlı sərnişin sayı (1-9) təyin edilə bilmədi.`, 'Səs qəbulu');
        }
        break;
      }
    }
  }

  /**
   * Applies a full natural language query (Day 25 core completion criterion)
   * Example: "Bakıdan İstanbula sabah iki nəfər" -> fills origin, destination, date, passengers.
   * @param {string} query
   * @returns {object} Extracted query data
   */
  applyVoiceQuery(query) {
    if (!query) return null;

    const parsed = parseVoiceSearchQuery(query);
    let matchedFieldsCount = 0;

    // 1. Origin
    if (parsed.origin) {
      this.originAutocomplete?.setAirport(parsed.origin);
      this.clearFieldError('origin-error');
      const originInput = this.form.querySelector('#origin-input');
      if (originInput) this.flashField(originInput);
      matchedFieldsCount++;
    }

    // 2. Destination
    if (parsed.destination) {
      this.destAutocomplete?.setAirport(parsed.destination);
      this.clearFieldError('dest-error');
      const destInput = this.form.querySelector('#dest-input');
      if (destInput) this.flashField(destInput);
      matchedFieldsCount++;
    }

    // 3. Date
    if (parsed.date && this.dateInput) {
      this.dateInput.value = parsed.date;
      this.clearFieldError('date-error');
      this.flashField(this.dateInput);
      matchedFieldsCount++;
    }

    // 4. Passengers
    if (parsed.passengers && parsed.passengers >= 1 && parsed.passengers <= 9) {
      this.passengers = parsed.passengers;
      this.updateStepperState();
      if (this.displayEl) this.flashField(this.displayEl);
      matchedFieldsCount++;
    }

    if (matchedFieldsCount > 0) {
      toast.success(`Səsli axtarış uğurla tətbiq edildi: "${query}"`, 'Səs Tanındı');
    } else {
      toast.warning(`"${query}" cümləsindən axtarış parametrləri tapılmadı. Məs: "Bakıdan İstanbula sabah 2 nəfər"`, 'Səs Qəbulu');
    }

    return parsed;
  }

  showVoiceOverlay(statusText, transcriptText) {
    if (!this.overlay) return;
    if (this.statusEl) this.statusEl.textContent = statusText || 'Dinləyirəm...';
    if (this.transcriptEl) this.transcriptEl.textContent = transcriptText || 'Danışın...';
    this.overlay.classList.add('is-visible');
  }

  updateVoiceOverlayTranscript(transcript) {
    if (this.transcriptEl && transcript) {
      this.transcriptEl.textContent = transcript;
    }
  }

  hideVoiceOverlay() {
    if (this.overlay) {
      this.overlay.classList.remove('is-visible');
    }
    // Remove listening animation from all mic buttons
    this.form.querySelectorAll('.btn-field-mic, .btn-voice-global').forEach((btn) => {
      btn.classList.remove('is-listening');
    });
  }

  flashField(element) {
    if (!element) return;
    element.classList.remove('voice-autofilled');
    // Force reflow
    void element.offsetWidth;
    element.classList.add('voice-autofilled');
    setTimeout(() => {
      element.classList.remove('voice-autofilled');
    }, 1600);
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
