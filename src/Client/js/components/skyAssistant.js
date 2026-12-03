/**
 * SkyReserve - SkyAssistant AI Concierge Client Component
 * Provides an intelligent conversational assistant for FAQ, baggage policies,
 * flight cancellation tiers, live tracking, and quick navigation.
 */

import { http } from '../api/http.js';
import { API_CONFIG } from '../api/config.js';
import { i18n } from '../utils/i18n.js';
import { speechService } from '../utils/speechSynthesis.js';
import { speechRecognition, SpeechRecognitionService } from '../utils/speechRecognition.js';
import { toast } from './toast.js';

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
    this.setupInitialGreeting();
  }

  render() {
    const isEn = i18n.getLanguage() === 'en';
    const fabLabel = isEn ? 'SkyAssistant' : 'SkyKöməkçi';
    const title = 'SkyAssistant AI';
    const subtitle = isEn ? 'Intelligent Concierge' : 'Ağıllı Köməkçi';
    const placeholder = isEn ? 'Ask a question...' : 'Sualınızı yazın...';

    this.root.innerHTML = `
      <!-- Floating Action Button -->
      <button type="button" class="sky-assistant-fab" id="sky-assistant-fab" aria-label="${fabLabel}" title="${fabLabel}">
        <span class="fab-icon" aria-hidden="true">✨</span>
        <span class="fab-text">${fabLabel}</span>
      </button>

      <!-- Chat Drawer Panel -->
      <aside class="sky-assistant-panel" id="sky-assistant-panel" aria-label="SkyAssistant AI Söhbət Pəncərəsi" role="dialog" aria-hidden="true">
        <header class="sky-assistant-header">
          <div class="sky-assistant-title-group">
            <div class="sky-assistant-avatar" aria-hidden="true">✈️</div>
            <div>
              <h2 class="sky-assistant-title">${title}</h2>
              <div class="sky-assistant-subtitle">
                <span class="sky-status-dot" aria-hidden="true"></span>
                <span>${subtitle}</span>
              </div>
            </div>
          </div>
          <button type="button" class="sky-assistant-close-btn" id="sky-assistant-close" aria-label="Bağla" title="Bağla">✕</button>
        </header>

        <div class="sky-assistant-body" id="sky-assistant-messages" role="log" aria-live="polite"></div>

        <div class="sky-assistant-chips" id="sky-assistant-chips"></div>

        <form class="sky-assistant-footer" id="sky-assistant-form">
          <button type="button" class="sky-assistant-mic-btn" id="sky-assistant-mic" title="Səslə deyin / Speak with voice" aria-label="Səslə sual ver">
            🎙️
          </button>
          <input type="text" class="sky-assistant-input" id="sky-assistant-input" placeholder="${placeholder}" autocomplete="off" maxlength="300" />
          <button type="submit" class="sky-assistant-send-btn" id="sky-assistant-send" title="Göndər" aria-label="Göndər">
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
    const isEn = i18n.getLanguage() === 'en';
    const welcome = isEn
      ? "Hello! I am SkyAssistant. I'm here to help you with baggage rules, ticket cancellations & refund tiers, live flight tracking, and booking policies."
      : "Salam! Mən SkyAssistant. Uçuşlar, baqaj qaydaları, biletin ləğvi və geri qaytarılması, canlı izləmə və digər suallarınız üçün kömək etməyə hazıram.";

    const defaultChips = isEn
      ? [
          "Baggage policies",
          "Refund percentages",
          "Live flight radar",
          "10-minute hold lock"
        ]
      : [
          "Baqaj qaydaları",
          "Bilet ləğvi faizləri",
          "Canlı uçuş izləmə",
          "10 dəqiqəlik hold"
        ];

    this.addAssistantMessage({
      answer: welcome,
      suggestedQuestions: defaultChips
    });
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
          answer: lang === 'en'
            ? "I am currently unable to process your request. Please try again shortly."
            : "Hazırda sualınızı emal etmək mümkün olmadı. Zəhmət olmasa bir az sonra yenidən cəhd edin."
        });
      }
    } catch (err) {
      this.hideTypingIndicator();
      this.addAssistantMessage({
        answer: lang === 'en'
          ? "Connection error. Please check your network and try again."
          : "Şəbəkə bağlantısı xətası baş verdi. Zəhmət olmasa yenidən cəhd edin."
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
      <button type="button" class="sky-msg-voice-btn" title="Cavabı dinlə / Listen">
        🔊 <span style="font-size: 11px;">Dinlə</span>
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
        <div class="sky-typing-indicator" aria-label="Yazılır...">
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
      toast.warning(
        lang === 'en'
          ? 'Web Speech API is not supported in this browser. Google Chrome or Microsoft Edge is recommended.'
          : 'Brauzeriniz Web Speech API dəstəkləmir. Google Chrome və ya Microsoft Edge tövsiyə olunur.',
        lang === 'en' ? 'Voice Support' : 'Səs Dəstəyi'
      );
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
      onResult: ({ transcript, isFinal }) => {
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
          toast.error(errMsg, lang === 'en' ? 'Voice Recognition Error' : 'Səs tanıma xətası');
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
