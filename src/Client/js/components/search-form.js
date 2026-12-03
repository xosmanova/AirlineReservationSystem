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
import { i18n } from '../utils/i18n.js';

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
    this.setupTripType();
    this.setupAutocompletes();
    this.setupSwapButton();
    this.setupDatePicker();
    this.setupPassengerStepper();
    this.setupFormSubmit();
    this.setupVoiceSearch();
  }

  setupTripType() {
    this.tripType = 'oneway';
    // The trip type tabs sit in the search card header, outside the <form> element
    const tripTabsScope = this.form.closest('.search-card-hero') || this.form;
    this.tripPills = tripTabsScope.querySelectorAll('[data-trip-type]');
    this.returnDateGroup = this.form.querySelector('#return-date-group');
    this.returnDateInput = this.form.querySelector('#return-date');

    this.tripPills.forEach(pill => {
      pill.addEventListener('click', (e) => {
        e.preventDefault();
        const type = pill.getAttribute('data-trip-type');
        this.setTripType(type);
      });
    });

    if (this.returnDateInput) {
      this.returnDateInput.addEventListener('change', () => {
        this.clearFieldError('return-date-error');
      });
    }
  }

  setTripType(type) {
    this.tripType = type === 'roundtrip' ? 'roundtrip' : 'oneway';
    this.tripPills.forEach(p => {
      const isSelected = p.getAttribute('data-trip-type') === this.tripType;
      p.classList.toggle('active', isSelected);
      p.setAttribute('aria-selected', isSelected ? 'true' : 'false');
    });

    if (this.returnDateGroup) {
      if (this.tripType === 'roundtrip') {
        this.returnDateGroup.style.display = 'block';
        if (this.returnDateInput && this.dateInput) {
          this.returnDateInput.min = this.dateInput.value || this.formatDate(new Date());
          if (!this.returnDateInput.value || this.returnDateInput.value < this.returnDateInput.min) {
            const dep = new Date((this.dateInput.value || this.formatDate(new Date())) + 'T00:00:00');
            dep.setDate(dep.getDate() + 3);
            this.returnDateInput.value = this.formatDate(dep);
          }
        }
      } else {
        this.returnDateGroup.style.display = 'none';
        this.clearFieldError('return-date-error');
      }
    }
  }

  setupAutocompletes() {
    const originInput = this.form.querySelector('#origin-input');
    const originId = this.form.querySelector('#origin-id');
    const destInput = this.form.querySelector('#dest-input');
    const destId = this.form.querySelector('#dest-id');

    if (originInput && originId) {
      this.originAutocomplete = new AirportAutocomplete(originInput, originId, {
        excludeId: () => destId?.value || null,
        onSelect: () => {
          this.clearFieldError('origin-error');
          if (destId?.value && originId.value === destId.value) {
            this.showFieldError('dest-error', 'search.sameAirportError');
          } else {
            this.clearFieldError('dest-error');
          }
        }
      });
    }

    if (destInput && destId) {
      this.destAutocomplete = new AirportAutocomplete(destInput, destId, {
        excludeId: () => originId?.value || null,
        onSelect: () => {
          this.clearFieldError('dest-error');
          if (originId?.value && destId.value === originId.value) {
            this.showFieldError('dest-error', 'search.sameAirportError');
          } else {
            this.clearFieldError('dest-error');
          }
        }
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

      if (!originAirport && !destAirport) return;

      // Animate button
      swapBtn.style.transform = 'rotate(180deg)';
      setTimeout(() => {
        swapBtn.style.transform = '';
      }, 300);

      // Swap selected airports. Clear both first: each field refuses an airport
      // that is still selected in the other field (excludeId), which blocked the swap.
      this.originAutocomplete?.clear();
      this.destAutocomplete?.clear();
      this.originAutocomplete?.setAirport(destAirport);
      this.destAutocomplete?.setAirport(originAirport);

      this.clearFieldError('origin-error');
      this.clearFieldError('dest-error');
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
      if (this.returnDateInput && this.tripType === 'roundtrip') {
        this.returnDateInput.min = this.dateInput.value;
        if (this.returnDateInput.value && this.returnDateInput.value < this.dateInput.value) {
          this.returnDateInput.value = this.dateInput.value;
        }
      }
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
      const isSingle = this.passengers === 1;
      const word = isSingle ? i18n.t('search.passengerSingle', 'sərnişin') : i18n.t('search.passengerPlural', 'sərnişin');
      this.displayEl.textContent = `${this.passengers} ${word}`;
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
        this.showFieldError('origin-error', 'search.errOrigin');
        hasError = true;
      }

      // 2. Destination validation
      if (!destAirport) {
        this.showFieldError('dest-error', 'search.errDest');
        hasError = true;
      }

      // 3. Same airport validation (baki-baki ede bilməyək)
      if (originAirport && destAirport && (originAirport.id === destAirport.id || (originAirport.city && destAirport.city && originAirport.city.toLowerCase() === destAirport.city.toLowerCase()))) {
        this.showFieldError('dest-error', 'search.sameAirportError');
        hasError = true;
      }

      // 4. Departure Date validation
      if (!dateVal) {
        this.showFieldError('date-error', 'search.errDate');
        hasError = true;
      } else {
        const selected = new Date(dateVal + 'T00:00:00');
        const today = new Date();
        today.setHours(0, 0, 0, 0);
        if (selected < today) {
          this.showFieldError('date-error', 'search.errDatePast');
          hasError = true;
        }
      }

      // 5. Return Date validation (if roundtrip)
      const returnDateVal = this.returnDateInput?.value;
      if (this.tripType === 'roundtrip') {
        if (!returnDateVal) {
          this.showFieldError('return-date-error', 'search.errReturnDate');
          hasError = true;
        } else if (returnDateVal < dateVal) {
          this.showFieldError('return-date-error', 'search.errReturnBeforeDeparture');
          hasError = true;
        }
      }

      if (hasError) {
        toast.error(i18n.t('search.errForm'), i18n.t('search.errFormTitle'));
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
        passengersCount: passengersCount,
        tripType: this.tripType
      });

      if (this.tripType === 'roundtrip' && returnDateVal) {
        params.set('returnDate', returnDateVal);
      }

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
          toast.warning(i18n.t('voice.notSupported'), i18n.t('voice.notSupportedTitle'));
          return;
        }
        this.startGlobalVoiceSearch();
      });
    }

    // Setup field-specific mic buttons
    this.setupFieldMic(this.micOrigin, 'origin', 'voice.promptOrigin');
    this.setupFieldMic(this.micDest, 'dest', 'voice.promptDest');
    this.setupFieldMic(this.micDate, 'date', 'voice.promptDate');
    this.setupFieldMic(this.micPassengers, 'passengers', 'voice.promptPassengers');

    // Global language change listener
    window.addEventListener('languagechange', (e) => {
      const isAz = e.detail?.lang === 'az';
      if (isAz) {
        this.btnLangAz?.classList.add('active');
        this.btnLangEn?.classList.remove('active');
      } else {
        this.btnLangAz?.classList.remove('active');
        this.btnLangEn?.classList.add('active');
      }
      const label = document.getElementById('voice-btn-label');
      if (label) label.textContent = i18n.t('search.voicePrompt');
      this.updateStepperState();
    });
  }

  switchVoiceLanguage(lang) {
    const shortLang = (lang === 'az-AZ' || lang === 'az') ? 'az' : 'en';
    i18n.setLanguage(shortLang);
  }

  startGlobalVoiceSearch() {
    if (speechRecognition.isListening) {
      speechRecognition.stop();
      this.hideVoiceOverlay();
      return;
    }

    const statusText = i18n.t('voice.listening');
    const placeholder = i18n.t('voice.globalPrompt');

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
      onError: (errMsg, code) => {
        this.hideVoiceOverlay();
        this.globalVoiceBtn?.classList.remove('is-listening');
        toast.error(this.voiceErrorMessage(code), i18n.t('voice.errorTitle'));
      },
      onEnd: () => {
        this.hideVoiceOverlay();
        this.globalVoiceBtn?.classList.remove('is-listening');
      }
    });
  }

  setupFieldMic(buttonEl, fieldType, promptKey) {
    if (!buttonEl) return;

    buttonEl.addEventListener('click', (e) => {
      e.preventDefault();
      e.stopPropagation();

      if (!SpeechRecognitionService.isSupported()) {
        toast.warning(i18n.t('voice.notSupported'), i18n.t('voice.notSupportedTitle'));
        return;
      }

      if (speechRecognition.isListening) {
        speechRecognition.stop();
        this.hideVoiceOverlay();
        return;
      }

      const statusText = i18n.t('voice.fieldListening');
      const promptText = i18n.t(promptKey);
      buttonEl.classList.add('is-listening');
      this.showVoiceOverlay(statusText, promptText);

      speechRecognition.start({
        onStart: () => {
          buttonEl.classList.add('is-listening');
          this.showVoiceOverlay(statusText, promptText);
        },
        onResult: ({ transcript, isFinal }) => {
          this.updateVoiceOverlayTranscript(transcript);

          if (isFinal) {
            this.hideVoiceOverlay();
            buttonEl.classList.remove('is-listening');
            this.applyFieldVoiceInput(fieldType, transcript);
          }
        },
        onError: (errMsg, code) => {
          this.hideVoiceOverlay();
          buttonEl.classList.remove('is-listening');
          toast.error(this.voiceErrorMessage(code), i18n.t('voice.errorTitle'));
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
          toast.success(i18n.tf('voice.originSet', { airport: `${airport.city} (${airport.iataCode})` }), i18n.t('voice.resultTitle'));
        } else {
          toast.warning(i18n.tf('voice.airportNotFound', { text: transcript }), i18n.t('voice.resultTitle'));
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
          toast.success(i18n.tf('voice.destSet', { airport: `${airport.city} (${airport.iataCode})` }), i18n.t('voice.resultTitle'));
        } else {
          toast.warning(i18n.tf('voice.airportNotFound', { text: transcript }), i18n.t('voice.resultTitle'));
        }
        break;
      }

      case 'date': {
        const date = parseSpokenDate(transcript);
        if (date && this.dateInput) {
          this.dateInput.value = date;
          this.clearFieldError('date-error');
          this.flashField(this.dateInput);
          toast.success(i18n.tf('voice.dateSet', { date }), i18n.t('voice.resultTitle'));
        } else {
          toast.warning(i18n.tf('voice.dateNotUnderstood', { text: transcript }), i18n.t('voice.resultTitle'));
        }
        break;
      }

      case 'passengers': {
        const count = parsePassengerCount(transcript);
        if (count && count >= 1 && count <= 9) {
          this.passengers = count;
          this.updateStepperState();
          if (this.displayEl) this.flashField(this.displayEl);
          toast.success(i18n.tf('voice.passengersSet', { count }), i18n.t('voice.resultTitle'));
        } else {
          toast.warning(i18n.tf('voice.passengersInvalid', { text: transcript }), i18n.t('voice.resultTitle'));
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

    // Check if same city/airport was spoken (e.g. Bakıdan Bakıya)
    if (parsed.origin && parsed.destination && (parsed.origin.id === parsed.destination.id || (parsed.origin.city && parsed.destination.city && parsed.origin.city.toLowerCase() === parsed.destination.city.toLowerCase()))) {
      this.showFieldError('dest-error', 'search.sameAirportError');
      toast.error(i18n.t('voice.sameCity'), i18n.t('voice.recognizedTitle'));
      return parsed;
    }

    // Check round-trip intent in spoken query
    const lower = query.toLowerCase();
    const isRound = lower.includes('ikitərəfli') || lower.includes('ikiterefli') || 
                    lower.includes('gediş-dönüş') || lower.includes('gedis-donus') || 
                    lower.includes('qayıt') || lower.includes('qayit') ||
                    lower.includes('round trip') || lower.includes('two way');
    if (isRound) {
      this.setTripType('roundtrip');
    }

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

    if (Boolean(parsed.origin) !== Boolean(parsed.destination)) {
      // Only one city recognized: its field is filled, the other one still has to be given
      toast.warning(i18n.t('voice.bothCitiesRequired'), i18n.t('voice.cityNotRecognizedTitle'));
    } else if (matchedFieldsCount > 0) {
      toast.success(i18n.tf('voice.queryApplied', { query }), i18n.t('voice.recognizedTitle'));
    } else {
      toast.warning(i18n.tf('voice.queryNotUnderstood', { query }), i18n.t('voice.resultTitle'));
    }

    return parsed;
  }

  showVoiceOverlay(statusText, transcriptText) {
    if (!this.overlay) return;
    if (this.statusEl) this.statusEl.textContent = statusText || i18n.t('voice.listening');
    if (this.transcriptEl) this.transcriptEl.textContent = transcriptText || i18n.t('voice.speakPrompt');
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

  /**
   * Shows a field error from an i18n key. The key is kept in data-i18n, so the
   * message follows a later language switch (i18n.applyTranslations).
   */
  showFieldError(errorId, messageKey) {
    const errorEl = document.getElementById(errorId);
    if (errorEl) {
      errorEl.setAttribute('data-i18n', messageKey);
      errorEl.textContent = i18n.t(messageKey);
      errorEl.classList.add('is-visible');
    }
  }

  clearFieldError(errorId) {
    const errorEl = document.getElementById(errorId);
    if (errorEl) {
      errorEl.removeAttribute('data-i18n');
      errorEl.textContent = '';
      errorEl.classList.remove('is-visible');
    }
  }

  /**
   * Speech recognition error text in the selected language, from the Web Speech API error code.
   */
  voiceErrorMessage(code) {
    switch (code) {
      case 'no-speech': return i18n.t('voice.errNoSpeech');
      case 'not-allowed':
      case 'service-not-allowed': return i18n.t('voice.errNotAllowed');
      case 'audio-capture': return i18n.t('voice.errAudioCapture');
      case 'network': return i18n.t('voice.errNetwork');
      case 'aborted': return i18n.t('voice.errAborted');
      case 'language-not-supported': return i18n.t('voice.errLanguage');
      case 'not-supported': return i18n.t('voice.notSupported');
      default: return i18n.t('voice.errGeneric');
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
