/**
 * SkyReserve - Speech Recognition Service (Web Speech API)
 * Conforms to web-conventions skill and PLAN.md Day 25.
 * Pure Vanilla ES6+ - Zero external dependencies.
 */

const SpeechRecognitionAPI = window.SpeechRecognition || window.webkitSpeechRecognition || null;

export const SPEECH_LANGUAGES = {
  AZERBAIJANI: 'az-AZ',
  ENGLISH: 'en-US'
};

export class SpeechRecognitionService {
  constructor(options = {}) {
    // Only Azerbaijani ('az-AZ') and English ('en-US') supported per specification
    this.defaultLang = options.lang === 'en-US' ? 'en-US' : 'az-AZ';
    this.continuous = options.continuous || false;
    this.interimResults = options.interimResults !== false; // Default true for live feedback
    this.recognition = null;
    this.isListening = false;

    // Callbacks
    this.onStart = options.onStart || null;
    this.onResult = options.onResult || null;
    this.onError = options.onError || null;
    this.onEnd = options.onEnd || null;

    this.initRecognition();
  }

  /**
   * Sets speech recognition language (supports 'az-AZ' and 'en-US').
   * @param {'az-AZ' | 'en-US' | 'az' | 'en'} langCode
   * @returns {string} The active language code
   */
  setLanguage(langCode) {
    if (langCode === 'en' || langCode === 'en-US') {
      this.defaultLang = 'en-US';
    } else {
      this.defaultLang = 'az-AZ';
    }
    if (this.recognition) {
      this.recognition.lang = this.defaultLang;
    }
    return this.defaultLang;
  }

  /**
   * Gets current active speech recognition language.
   * @returns {string}
   */
  getLanguage() {
    return this.defaultLang;
  }

  /**
   * Checks if the Web Speech API is supported in the current browser.
   * @returns {boolean}
   */
  static isSupported() {
    return Boolean(SpeechRecognitionAPI);
  }

  initRecognition() {
    if (!SpeechRecognitionAPI) {
      return;
    }

    try {
      this.recognition = new SpeechRecognitionAPI();
      this.recognition.lang = this.defaultLang;
      this.recognition.continuous = this.continuous;
      this.recognition.interimResults = this.interimResults;
      this.recognition.maxAlternatives = 1;

      this.recognition.onstart = () => {
        this.isListening = true;
        if (typeof this.onStart === 'function') {
          this.onStart();
        }
      };

      this.recognition.onresult = (event) => {
        let interimTranscript = '';
        let finalTranscript = '';

        for (let i = event.resultIndex; i < event.results.length; ++i) {
          const result = event.results[i];
          const transcript = result[0].transcript;

          if (result.isFinal) {
            finalTranscript += transcript;
          } else {
            interimTranscript += transcript;
          }
        }

        const currentTranscript = finalTranscript || interimTranscript;
        const isFinal = Boolean(finalTranscript);

        if (typeof this.onResult === 'function' && currentTranscript.trim().length > 0) {
          this.onResult({
            transcript: currentTranscript.trim(),
            isFinal,
            rawResults: event.results
          });
        }
      };

      this.recognition.onerror = (event) => {
        this.isListening = false;
        const errorMessage = this.mapErrorMessage(event.error);

        if (typeof this.onError === 'function') {
          this.onError(errorMessage, event.error);
        }
      };

      this.recognition.onend = () => {
        this.isListening = false;
        if (typeof this.onEnd === 'function') {
          this.onEnd();
        }
      };
    } catch (e) {
      console.warn('SpeechRecognition initialization error:', e);
      this.recognition = null;
    }
  }

  /**
   * Starts speech recognition session with optional custom handlers.
   * @param {object} [runtimeOptions]
   */
  start(runtimeOptions = {}) {
    if (!SpeechRecognitionAPI) {
      const err = 'Brauzeriniz Web Speech API dəstəkləmir (Google Chrome və ya Microsoft Edge tövsiyə olunur).';
      if (runtimeOptions.onError) runtimeOptions.onError(err, 'not-supported');
      else if (this.onError) this.onError(err, 'not-supported');
      return;
    }

    if (this.isListening) {
      this.stop();
    }

    if (runtimeOptions.lang && this.recognition) {
      this.recognition.lang = runtimeOptions.lang;
    } else if (this.recognition) {
      this.recognition.lang = this.defaultLang;
    }

    if (runtimeOptions.onStart) this.onStart = runtimeOptions.onStart;
    if (runtimeOptions.onResult) this.onResult = runtimeOptions.onResult;
    if (runtimeOptions.onError) this.onError = runtimeOptions.onError;
    if (runtimeOptions.onEnd) this.onEnd = runtimeOptions.onEnd;

    try {
      this.recognition.start();
    } catch (err) {
      console.warn('Failed to start recognition:', err);
    }
  }

  /**
   * Gracefully stops listening and processes final speech chunk.
   */
  stop() {
    if (this.recognition && this.isListening) {
      try {
        this.recognition.stop();
      } catch (e) {
        // Ignored if already stopped
      }
      this.isListening = false;
    }
  }

  /**
   * Aborts listening immediately discarding any interim transcription.
   */
  abort() {
    if (this.recognition) {
      try {
        this.recognition.abort();
      } catch (e) {
        // Ignored
      }
      this.isListening = false;
    }
  }

  /**
   * Maps browser SpeechRecognition error codes to clear Azerbaijani user messages.
   * @param {string} code
   * @returns {string}
   */
  mapErrorMessage(code) {
    switch (code) {
      case 'no-speech':
        return 'Heç bir səs eşidilmədi. Zəhmət olmasa mikrofona daha yaxın danışın.';
      case 'not-allowed':
      case 'service-not-allowed':
        return 'Mikrofon icazəsi verilmədi. Zəhmət olmasa brauzer tənzimləmələrindən mikrofona icazə verin.';
      case 'audio-capture':
        return 'Mikrofon tapılmadı və ya audio siqnal qəbul edilə bilmədi.';
      case 'network':
        return 'Bulud səs xidmətinə (Google/Edge Speech) qoşulmaq mümkün olmadı. Zəhmət olmasa internet bağlantınızı və mikrofon icazənizi yoxlayın.';
      case 'aborted':
        return 'Səs qəbulu dayandırıldı.';
      case 'language-not-supported':
        return 'Seçilmiş dil brauzerinizdə dəstəklənmir.';
      default:
        return 'Səs qəbul edilərkən xəta baş verdi. Zəhmət olmasa təkrar cəhd edin.';
    }
  }
}

// Export singleton helper for convenience
export const speechRecognition = new SpeechRecognitionService();
