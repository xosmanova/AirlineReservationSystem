/**
 * SkyReserve - SkyAssistant client component
 * Keyword-based FAQ helper (no AI model): baggage, meals, cancellation tiers,
 * live tracking, cheapest flight lookup and quick navigation.
 */

import { http } from '../api/http.js';
import { API_CONFIG } from '../api/config.js';
import { i18n } from '../utils/i18n.js';
import { speechService } from '../utils/speechSynthesis.js';
import { speechRecognition, SpeechRecognitionService } from '../utils/speechRecognition.js';
import { toast } from './toast.js';

// Input maxlength for a question; the API accepts up to 500 characters
const MAX_MESSAGE_LENGTH = 300;

export class SkyAssistantComponent {
  constructor() {
    this.isOpen = false;
    this.messages = [];
    this.isListening = false;
    this.init();
  }

  init() {
    if (document.getElementById('sky-assistant-root')) return;

    const root = document.createElement('div');
    root.id = 'sky-assistant-root';
    document.body.appendChild(root);
    this.root = root;

    this.render();
    this.bindEvents();
    this.keepClearOfMainActions();
    this.setupInitialGreeting();
    // Messages already in the log stay as they are; the fixed labels follow the language
    window.addEventListener('languagechange', () => this.applyLanguage());
  }

  render() {
    const fabLabel = i18n.t('assistant.fabLabel');
    const title = i18n.t('assistant.title');
    const subtitle = i18n.t('assistant.subtitle');
    const panelAria = i18n.t('assistant.panelAria');
    const placeholder = i18n.t('assistant.placeholder');
    const closeLabel = i18n.t('common.close');
    const micLabel = i18n.t('assistant.micLabel');
    const sendLabel = i18n.t('common.send');

    this.root.innerHTML = `
      <!-- Floating Action Button -->
      <button type="button" class="sky-assistant-fab" id="sky-assistant-fab" aria-label="${fabLabel}" title="${fabLabel}">
        <span class="fab-icon" aria-hidden="true">✨</span>
        <span class="fab-text">${fabLabel}</span>
      </button>

      <!-- Chat Drawer Panel -->
      <aside class="sky-assistant-panel" id="sky-assistant-panel" aria-label="${panelAria}" role="dialog" aria-hidden="true">
        <header class="sky-assistant-header">
          <div class="sky-assistant-title-group">
            <div class="sky-assistant-avatar" aria-hidden="true">✈️</div>
            <div>
              <h2 class="sky-assistant-title">${title}</h2>
              <div class="sky-assistant-subtitle">
                <span class="sky-status-dot" aria-hidden="true"></span>
                <span class="sky-assistant-subtitle-text">${subtitle}</span>
              </div>
            </div>
          </div>
          <button type="button" class="sky-assistant-close-btn" id="sky-assistant-close" aria-label="${closeLabel}" title="${closeLabel}">✕</button>
        </header>

        <div class="sky-assistant-body" id="sky-assistant-messages" role="log" aria-live="polite"></div>

        <div class="sky-assistant-chips" id="sky-assistant-chips"></div>

        <form class="sky-assistant-footer" id="sky-assistant-form">
          <button type="button" class="sky-assistant-mic-btn" id="sky-assistant-mic" title="${micLabel}" aria-label="${micLabel}">
            🎙️
          </button>
          <input type="text" class="sky-assistant-input" id="sky-assistant-input" placeholder="${placeholder}" autocomplete="off" maxlength="${MAX_MESSAGE_LENGTH}" />
          <button type="submit" class="sky-assistant-send-btn" id="sky-assistant-send" title="${sendLabel}" aria-label="${sendLabel}">
            ➤
          </button>
        </form>
      </aside>
    `;

    this.panel = this.root.querySelector('#sky-assistant-panel');
    this.messagesContainer = this.root.querySelector('#sky-assistant-messages');
    this.chipsContainer = this.root.querySelector('#sky-assistant-chips');
    this.input = this.root.querySelector('#sky-assistant-input');
    this.micBtn = this.root.querySelector('#sky-assistant-mic');
    this.form = this.root.querySelector('#sky-assistant-form');
  }

  setupInitialGreeting() {
    const welcome = i18n.t('assistant.welcome');
    const defaultChips = [
      i18n.t('assistant.chipBaggage'),
      i18n.t('assistant.chipRefund'),
      i18n.t('assistant.chipTracking'),
      i18n.t('assistant.chipHold')
    ];

    this.addAssistantMessage({
      answer: welcome,
      suggestedQuestions: defaultChips
    });
  }

  /**
   * Moves the button up while it would cover an element marked with data-fab-avoid
   * (the hero search bar, the pay and seat-hold buttons). The overlap is measured against
   * the button's normal place, so it goes back down as soon as the element scrolls away.
   */
  keepClearOfMainActions() {
    const fab = this.root.querySelector('#sky-assistant-fab');
    const GAP = 12;
    let frame = 0;

    const update = () => {
      frame = 0;
      const rect = fab.getBoundingClientRect();
      const offset = parseFloat(getComputedStyle(fab).getPropertyValue('--fab-offset')) || 0;
      const bottom = window.innerHeight - offset;
      const top = bottom - rect.height;

      let lift = 0;
      document.querySelectorAll('[data-fab-avoid]').forEach((el) => {
        const r = el.getBoundingClientRect();
        if (!r.width || !r.height) return; // hidden
        const overlaps = r.left < rect.right && r.right > rect.left && r.top < bottom && r.bottom > top;
        if (overlaps) lift = Math.max(lift, bottom - r.top + GAP);
      });
      this.root.style.setProperty('--fab-lift', `${Math.round(lift)}px`);
    };

    const schedule = () => {
      if (!frame) frame = requestAnimationFrame(update);
    };
    window.addEventListener('scroll', schedule, { passive: true });
    window.addEventListener('resize', schedule);
    // Buttons appear and the layout changes after the page loads its data
    new ResizeObserver(schedule).observe(document.body);
    schedule();
  }

  bindEvents() {
    const fab = this.root.querySelector('#sky-assistant-fab');
    const closeBtn = this.root.querySelector('#sky-assistant-close');

    fab.addEventListener('click', () => this.toggle());
    closeBtn.addEventListener('click', () => this.close());

    this.form.addEventListener('submit', (e) => {
      e.preventDefault();
      const text = this.input.value.trim();
      if (!text) return;
      this.sendUserMessage(text);
      this.input.value = '';
    });

    // Voice recognition
    this.micBtn.addEventListener('click', () => this.toggleVoiceRecognition());
  }

  applyLanguage() {
    const fabLabel = i18n.t('assistant.fabLabel');
    const fab = this.root.querySelector('#sky-assistant-fab');
    if (fab) {
      fab.setAttribute('aria-label', fabLabel);
      fab.title = fabLabel;
      const fabText = fab.querySelector('.fab-text');
      if (fabText) fabText.textContent = fabLabel;
    }

    this.panel.setAttribute('aria-label', i18n.t('assistant.panelAria'));
    const titleEl = this.root.querySelector('.sky-assistant-title');
    if (titleEl) titleEl.textContent = i18n.t('assistant.title');
    const subtitleEl = this.root.querySelector('.sky-assistant-subtitle-text');
    if (subtitleEl) subtitleEl.textContent = i18n.t('assistant.subtitle');

    const setLabel = (el, text) => {
      if (!el) return;
      el.title = text;
      el.setAttribute('aria-label', text);
    };
    setLabel(this.root.querySelector('#sky-assistant-close'), i18n.t('common.close'));
    setLabel(this.micBtn, i18n.t('assistant.micLabel'));
    setLabel(this.root.querySelector('#sky-assistant-send'), i18n.t('common.send'));
    this.input.placeholder = i18n.t('assistant.placeholder');
  }

  toggle() {
    if (this.isOpen) {
      this.close();
    } else {
      this.open();
    }
  }

  open() {
    this.isOpen = true;
    this.panel.classList.add('is-open');
    this.panel.setAttribute('aria-hidden', 'false');
    setTimeout(() => this.input.focus(), 150);
  }

  close() {
    this.isOpen = false;
    this.panel.classList.remove('is-open');
    this.panel.setAttribute('aria-hidden', 'true');
    if (this.isListening) {
      speechRecognition.stop();
      this.isListening = false;
      this.micBtn.classList.remove('is-listening');
    }
  }

  async sendUserMessage(text) {
    this.addUserMessage(text);
    this.showTypingIndicator();

    const lang = i18n.getLanguage() || 'az';

    try {
      const response = await http.post(API_CONFIG.ENDPOINTS.AI_CHAT, {
        message: text,
        language: lang
      });

      this.hideTypingIndicator();

      const chatData = response && typeof response === 'object' && 'data' in response ? response.data : response;
      if (chatData && chatData.answer) {
        this.addAssistantMessage(chatData);
      } else {
        this.addAssistantMessage({
          answer: i18n.t('assistant.processError')
        });
      }
    } catch (err) {
      this.hideTypingIndicator();
      // 429: the API's per-IP limit for the assistant, not a connection problem
      this.addAssistantMessage({
        answer: i18n.t(err?.statusCode === 429 ? 'assistant.rateLimited' : 'assistant.networkError')
      });
    }
  }

  addUserMessage(text) {
    const el = document.createElement('div');
    el.className = 'sky-msg is-user';
    el.innerHTML = `<div class="sky-msg-bubble">${escapeHtml(text)}</div>`;
    this.messagesContainer.appendChild(el);
    this.scrollToBottom();
  }

  addAssistantMessage(data) {
    const el = document.createElement('div');
    el.className = 'sky-msg is-assistant';

    let actionHtml = '';
    // Only relative links (e.g. "faq.html#hold"): any ":" means a scheme (javascript:, https:, also
    // "java<tab>script:" since browsers strip tabs), so such a link is not rendered
    if (data.actionUrl && data.actionTitle && !String(data.actionUrl).includes(':')) {
      actionHtml = `
        <div class="sky-msg-action">
          <a href="${escapeHtml(data.actionUrl)}" class="sky-msg-action-btn">
            <span>🔗</span>
            <span>${escapeHtml(data.actionTitle)}</span>
          </a>
        </div>
      `;
    }

    el.innerHTML = `
      <div class="sky-msg-bubble">
        ${escapeHtml(data.answer)}
        ${actionHtml}
      </div>
      <button type="button" class="sky-msg-voice-btn" title="${escapeHtml(i18n.t('assistant.listenTitle'))}">
        🔊 <span style="font-size: 11px;">${escapeHtml(i18n.t('common.listen'))}</span>
      </button>
    `;

    // Bind voice speak button
    const speakBtn = el.querySelector('.sky-msg-voice-btn');
    if (speakBtn) {
      speakBtn.addEventListener('click', () => {
        speechService.speak(data.answer, {
          lang: i18n.getLanguage() === 'en' ? 'en-US' : 'az-AZ'
        });
      });
    }

    this.messagesContainer.appendChild(el);
    this.scrollToBottom();

    // Update prompt chips
    this.renderChips(data.suggestedQuestions || []);
  }

  renderChips(chips) {
    this.chipsContainer.innerHTML = '';
    if (!chips || chips.length === 0) return;

    chips.forEach(q => {
      const btn = document.createElement('button');
      btn.type = 'button';
      btn.className = 'sky-chip-btn';
      btn.textContent = q;
      btn.addEventListener('click', () => {
        this.sendUserMessage(q);
      });
      this.chipsContainer.appendChild(btn);
    });
  }

  showTypingIndicator() {
    if (this.typingEl) return;
    this.typingEl = document.createElement('div');
    this.typingEl.className = 'sky-msg is-assistant';
    this.typingEl.innerHTML = `
      <div class="sky-msg-bubble">
        <div class="sky-typing-indicator" aria-label="${escapeHtml(i18n.t('assistant.typing'))}">
          <span class="sky-typing-dot"></span>
          <span class="sky-typing-dot"></span>
          <span class="sky-typing-dot"></span>
        </div>
      </div>
    `;
    this.messagesContainer.appendChild(this.typingEl);
    this.scrollToBottom();
  }

  hideTypingIndicator() {
    if (this.typingEl) {
      this.typingEl.remove();
      this.typingEl = null;
    }
  }

  scrollToBottom() {
    this.messagesContainer.scrollTop = this.messagesContainer.scrollHeight;
  }

  toggleVoiceRecognition() {
    const lang = i18n.getLanguage() || 'az';

    if (!SpeechRecognitionService.isSupported()) {
      toast.warning(i18n.t('voice.notSupported'), i18n.t('voice.notSupportedTitle'));
      return;
    }

    if (this.isListening || speechRecognition.isListening) {
      speechRecognition.stop();
      this.isListening = false;
      this.micBtn.classList.remove('is-listening');
      return;
    }

    const speechLang = lang === 'en' ? 'en-US' : 'az-AZ';
    this.isListening = true;
    this.micBtn.classList.add('is-listening');

    speechRecognition.start({
      lang: speechLang,
      onStart: () => {
        this.isListening = true;
        this.micBtn.classList.add('is-listening');
      },
      onResult: ({ transcript: rawTranscript, isFinal }) => {
        // maxlength does not apply to values set from code; the API refuses questions over 500 characters
        const transcript = (rawTranscript || '').slice(0, MAX_MESSAGE_LENGTH);
        if (transcript) {
          this.input.value = transcript;
        }
        if (isFinal && transcript) {
          this.sendUserMessage(transcript);
          this.input.value = '';
        }
      },
      onError: (errMsg) => {
        this.isListening = false;
        this.micBtn.classList.remove('is-listening');
        if (errMsg) {
          toast.error(errMsg, i18n.t('voice.errorTitle'));
        }
      },
      onEnd: () => {
        this.isListening = false;
        this.micBtn.classList.remove('is-listening');
      }
    });
  }
}

function escapeHtml(str) {
  if (!str) return '';
  return str
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

let instance = null;
export function initSkyAssistant() {
  if (!instance) {
    instance = new SkyAssistantComponent();
  }
  return instance;
}
