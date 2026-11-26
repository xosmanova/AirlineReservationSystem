/**
 * SkyReserve - Speech Synthesis Service (Web Speech API / TTS)
 * Handles text-to-speech announcement with smart fallback: az-AZ -> tr-TR -> en-US.
 * Conforms to web-conventions and taste-skill standards.
 * Pure Vanilla ES6+ - Zero external dependencies.
 */

const STORAGE_KEY = 'skyreserve_voice_assistant';

export class SpeechSynthesisService {
  constructor() {
    this.synth = typeof window !== 'undefined' && 'speechSynthesis' in window ? window.speechSynthesis : null;
    this.voices = [];
    this.activeUtterance = null;
    this.selectedVoice = null;

    if (this.synth) {
      this.loadVoices();
      if ('onvoiceschanged' in this.synth) {
        this.synth.onvoiceschanged = () => {
          this.loadVoices();
        };
      }
    }
  }

  /**
   * Checks whether SpeechSynthesis is supported by the current browser.
   * @returns {boolean}
   */
  isSupported() {
    return Boolean(this.synth && typeof window.SpeechSynthesisUtterance !== 'undefined');
  }

  /**
   * Checks whether the user has voice assistant enabled.
   * Defaults to true unless explicitly muted in localStorage.
   * @returns {boolean}
   */
  isEnabled() {
    try {
      const stored = localStorage.getItem(STORAGE_KEY);
      if (stored === null) return true; // Default ON
      return stored === 'true';
    } catch {
      return true;
    }
  }

  /**
   * Enables or disables the voice assistant announcements.
   * @param {boolean} enabled
   * @returns {boolean}
   */
  setEnabled(enabled) {
    try {
      localStorage.setItem(STORAGE_KEY, enabled ? 'true' : 'false');
    } catch {
      // Ignored in private modes
    }

    if (!enabled && this.synth) {
      this.stop();
    }

    // Dispatch global event for reactive UI updates (e.g. navbar icon)
    if (typeof window !== 'undefined') {
      window.dispatchEvent(new CustomEvent('voiceAssistantToggle', {
        detail: { enabled: Boolean(enabled) }
      }));
    }

    return Boolean(enabled);
  }

  /**
   * Toggles the voice assistant state.
   * @returns {boolean} New state
   */
  toggle() {
    return this.setEnabled(!this.isEnabled());
  }

  /**
   * Loads and caches available synthesis voices.
   */
  loadVoices() {
    if (!this.synth) return;
    try {
      this.voices = this.synth.getVoices() || [];
    } catch (e) {
      console.warn('Failed to get synthesis voices:', e);
      this.voices = [];
    }
  }

  /**
   * Finds the best matching voice using priority fallback:
   * az-AZ (Azerbaijani) -> tr-TR (Turkish closely related phonetics) -> en-US (English) -> Default.
   * @param {'az-AZ'|'en-US'|string} [targetLang='az-AZ']
   * @returns {SpeechSynthesisVoice|null}
   */
  resolveVoice(targetLang = 'az-AZ') {
    if (!this.voices || this.voices.length === 0) {
      this.loadVoices();
    }

    if (!this.voices || this.voices.length === 0) {
      return null;
    }

    const langLower = targetLang.toLowerCase();

    // 1. Direct language match
    const directMatch = this.voices.find(v => v.lang && v.lang.toLowerCase() === langLower);
    if (directMatch) return directMatch;

    // 2. Prefix match (e.g. 'az' for 'az-AZ', 'en' for 'en-US')
    const prefix = langLower.split('-')[0];
    const prefixMatch = this.voices.find(v => v.lang && v.lang.toLowerCase().startsWith(prefix));
    if (prefixMatch) return prefixMatch;

    // 3. Fallback strategy for Azerbaijani: tr-TR (Turkish) -> en-US (English)
    if (prefix === 'az') {
      const turkishMatch = this.voices.find(v => v.lang && v.lang.toLowerCase().startsWith('tr'));
      if (turkishMatch) return turkishMatch;

      const englishMatch = this.voices.find(v => v.lang && v.lang.toLowerCase().startsWith('en'));
      if (englishMatch) return englishMatch;
    }

    // 4. Default voice or first available
    return this.voices.find(v => v.default) || this.voices[0] || null;
  }

  /**
   * Speaks a given text announcement.
   * @param {string} text The text to speak
   * @param {object} [options]
   * @param {string} [options.lang='az-AZ'] Language code
   * @param {number} [options.rate=0.95] Speech rate (0.1 to 10)
   * @param {number} [options.pitch=1.0] Pitch (0 to 2)
   * @param {number} [options.volume=1.0] Volume (0 to 1)
   * @param {boolean} [options.force=false] Force speak even if voice assistant is toggled off
   * @param {function} [options.onStart]
   * @param {function} [options.onEnd]
   * @param {function} [options.onError]
   * @returns {boolean} Whether speech was initiated
   */
  speak(text, options = {}) {
    if (!this.isSupported() || !text) {
      return false;
    }

    // Check if voice assistant is muted unless forced
    if (!options.force && !this.isEnabled()) {
      return false;
    }

    try {
      // Cancel any ongoing speech to avoid overlapping audio
      this.stop();

      const utterance = new window.SpeechSynthesisUtterance(text);
      const lang = options.lang || 'az-AZ';
      const voice = this.resolveVoice(lang);

      if (voice) {
        utterance.voice = voice;
        utterance.lang = voice.lang || lang;
      } else {
        utterance.lang = lang;
      }

      utterance.rate = typeof options.rate === 'number' ? options.rate : 0.95;
      utterance.pitch = typeof options.pitch === 'number' ? options.pitch : 1.0;
      utterance.volume = typeof options.volume === 'number' ? options.volume : 1.0;

      utterance.onstart = () => {
        this.activeUtterance = utterance;
        if (typeof options.onStart === 'function') options.onStart();
      };

      utterance.onend = () => {
        this.activeUtterance = null;
        if (typeof options.onEnd === 'function') options.onEnd();
      };

      utterance.onerror = (e) => {
        this.activeUtterance = null;
        if (typeof options.onError === 'function') options.onError(e);
      };

      this.synth.speak(utterance);
      return true;
    } catch (err) {
      console.warn('SpeechSynthesis error:', err);
      return false;
    }
  }

  /**
   * Spells out a booking reference / PNR code letter by letter for maximum clarity.
   * Example: "X5JP76" -> "X . 5 . J . P . 7 . 6"
   * @param {string} pnr
   * @param {object} [options]
   * @returns {boolean}
   */
  speakSpellOut(pnr, options = {}) {
    if (!pnr) return false;
    const cleanPnr = pnr.trim().toUpperCase();
    const spaced = cleanPnr.split('').join(' , ');
    const intro = options.intro || 'Sizin PNR rezervasiya kodunuz:';
    const text = `${intro} ${spaced}`;

    return this.speak(text, {
      rate: 0.85, // Slower rate for clear letter-by-letter comprehension
      ...options
    });
  }

  /**
   * Stops any currently active or queued speech synthesis utterances.
   */
  stop() {
    if (this.synth) {
      try {
        this.synth.cancel();
      } catch (e) {
        // Ignored
      }
      this.activeUtterance = null;
    }
  }
}

// Export singleton instance for app-wide use
export const speechService = new SpeechSynthesisService();
