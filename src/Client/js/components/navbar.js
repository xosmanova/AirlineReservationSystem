/**
 * SkyReserve - Navbar Component
 * Renders consistent, accessible navigation with authentication state and voice assistant toggle.
 * Pure Vanilla ES6+ - Zero external dependencies.
 */

import { http } from '../api/http.js';
import { speechService } from '../utils/speechSynthesis.js';
import { toast } from './toast.js';
import { i18n } from '../utils/i18n.js';
import { markActiveLinks } from '../utils/activeLinks.js';

export class NavbarComponent {
  constructor(containerSelector = '#navbar-container') {
    this.container = document.querySelector(containerSelector);
    this.init();
  }

  getUser() {
    try {
      const raw = localStorage.getItem('skyreserve_user');
      return raw ? JSON.parse(raw) : null;
    } catch {
      return null;
    }
  }

  render() {
    if (!this.container) return;

    const user = this.getUser();
    const currentPath = window.location.pathname.toLowerCase();
    const currentLang = i18n.getLanguage();

    const isFlights = currentPath.endsWith('index.html') || currentPath.endsWith('/') || currentPath === '';
    const isMyTrips = currentPath.endsWith('my-trips.html');
    const isVoiceActive = speechService.isEnabled();
    const currentTheme = getCurrentTheme();
    const isDark = currentTheme === 'dark';

    const langSwitchHtml = `
      <div class="lang-switch-navbar" role="group" aria-label="Dili seçin / Choose language">
        <button type="button" class="btn-nav-lang ${currentLang === 'az' ? 'active' : ''}" data-lang="az" title="Azərbaycan dili">AZ</button>
        <button type="button" class="btn-nav-lang ${currentLang === 'en' ? 'active' : ''}" data-lang="en" title="English">EN</button>
      </div>
    `;

    const themeToggleHtml = `
      <button type="button" class="btn-nav-theme" id="btn-nav-theme" title="${i18n.t(isDark ? 'nav.themeLight' : 'nav.themeDark')}" aria-label="${i18n.t(isDark ? 'nav.themeLight' : 'nav.themeDark')}">
        <span class="theme-icon" aria-hidden="true">${isDark ? '☀️' : '🌙'}</span>
        <span class="theme-label">${i18n.t(isDark ? 'nav.themeLightBtn' : 'nav.themeDarkBtn')}</span>
      </button>
    `;

    const voiceToggleHtml = `
      <button type="button" class="btn-voice-assistant-toggle ${isVoiceActive ? 'is-active' : ''}" title="${isVoiceActive ? i18n.t('nav.voiceTitleActive') : i18n.t('nav.voiceTitleMuted')}" aria-label="${isVoiceActive ? i18n.t('nav.voiceTitleActive') : i18n.t('nav.voiceTitleMuted')}" aria-pressed="${isVoiceActive}">
        <span class="voice-assistant-icon" aria-hidden="true">${isVoiceActive ? '🔊' : '🔇'}</span>
        <span class="voice-assistant-label">${isVoiceActive ? i18n.t('nav.voiceActive') : i18n.t('nav.voiceMuted')}</span>
      </button>
    `;

    const authHtml = user
      ? `
        <div class="user-pill">
          <span class="user-avatar" aria-hidden="true">${(user.firstName || user.email || 'U')[0]}</span>
          <span class="user-name">${escapeHtml(user.firstName || '')} ${escapeHtml(user.lastName || '')}</span>
          ${user.roles && user.roles.includes('Admin') ? '<span class="badge badge-warning">Admin</span>' : ''}
        </div>
        <button type="button" class="btn btn-outline btn-sm btn-logout" id="btn-logout" title="${i18n.t('nav.logout')}">
          ${i18n.t('nav.logout')}
        </button>
      `
      : `
        <a href="login.html" class="btn btn-ghost btn-sm">${i18n.t('nav.login')}</a>
        <a href="register.html" class="btn btn-primary btn-sm">${i18n.t('nav.register')}</a>
      `;

    const drawerAuthHtml = user
      ? `
        <div class="user-pill" style="align-self: flex-start; margin-bottom: var(--space-2);">
          <span class="user-avatar" aria-hidden="true">${(user.firstName || user.email || 'U')[0]}</span>
          <span class="user-name">${escapeHtml(user.firstName || '')} ${escapeHtml(user.lastName || '')}</span>
        </div>
        <button type="button" class="btn btn-danger btn-block btn-logout">${i18n.t('nav.logout')}</button>
      `
      : `
        <a href="login.html" class="btn btn-outline btn-block" style="color: #ffffff; border-color: rgba(255,255,255,0.4);">${i18n.t('nav.login')}</a>
        <a href="register.html" class="btn btn-primary btn-block">${i18n.t('nav.register')}</a>
      `;

    this.container.innerHTML = `
      <header class="navbar">
        <div class="container">
          <div style="display: flex; align-items: center; gap: var(--space-6);">
            <a href="index.html" class="navbar-brand">
              <span class="plane-icon" aria-hidden="true">✈️</span>
              <span>SkyReserve</span>
            </a>

            <nav class="navbar-nav d-none d-md-flex" style="display: flex; gap: var(--space-4); align-items: center;">
              <a href="flights.html" class="nav-link">${i18n.t('nav.flights')}</a>
              <a href="tracking.html" class="nav-link">${i18n.t('nav.tracking')}</a>
              <a href="my-trips.html" class="nav-link">${i18n.t('nav.myTrips')}</a>
            </nav>
          </div>

          <div class="navbar-auth">
            ${langSwitchHtml}
            ${themeToggleHtml}
            ${voiceToggleHtml}
            ${authHtml}
          </div>

          <button class="navbar-toggle" aria-expanded="false" aria-label="${i18n.t('nav.menuOpen')}" id="navbar-toggle">
            <span></span>
            <span></span>
            <span></span>
          </button>
        </div>

        <div class="navbar-drawer" id="navbar-drawer" aria-hidden="true">
          <nav class="drawer-nav" style="display: flex; flex-direction: column; gap: var(--space-2); margin-bottom: var(--space-4);">
            <a href="flights.html" class="nav-link" style="color: #ffffff; padding: 8px 0; border-bottom: 1px solid rgba(255,255,255,0.1); font-size: 15px;">✈️ ${i18n.t('nav.flights')}</a>
            <a href="tracking.html" class="nav-link" style="color: #ffffff; padding: 8px 0; border-bottom: 1px solid rgba(255,255,255,0.1); font-size: 15px;">🌍 ${i18n.t('nav.tracking')}</a>
            <a href="my-trips.html" class="nav-link" style="color: #ffffff; padding: 8px 0; border-bottom: 1px solid rgba(255,255,255,0.1); font-size: 15px;">🎫 ${i18n.t('nav.myTrips')}</a>
          </nav>

          <div class="drawer-auth">
            <div style="display: flex; gap: var(--space-2); align-items: center;">
              ${langSwitchHtml}
              ${themeToggleHtml}
            </div>
            ${voiceToggleHtml}
            ${drawerAuthHtml}
          </div>
        </div>
      </header>
    `;

    this.bindEvents();
    // The navbar is rebuilt on login, logout and language change, so the active link is marked after every render
    markActiveLinks();
  }

  bindEvents() {
    const toggleBtn = this.container.querySelector('#navbar-toggle');
    const drawer = this.container.querySelector('#navbar-drawer');

    if (toggleBtn && drawer) {
      toggleBtn.addEventListener('click', () => {
        const isExpanded = toggleBtn.getAttribute('aria-expanded') === 'true';
        toggleBtn.setAttribute('aria-expanded', !isExpanded);
        drawer.setAttribute('aria-hidden', isExpanded);
        drawer.classList.toggle('is-open', !isExpanded);
      });
    }

    const langButtons = this.container.querySelectorAll('.btn-nav-lang');
    langButtons.forEach(btn => {
      btn.addEventListener('click', (e) => {
        e.preventDefault();
        const selected = btn.getAttribute('data-lang');
        i18n.setLanguage(selected);
      });
    });

    const themeButtons = this.container.querySelectorAll('.btn-nav-theme');
    themeButtons.forEach(btn => {
      btn.addEventListener('click', (e) => {
        e.preventDefault();
        const active = getCurrentTheme();
        const next = active === 'dark' ? 'light' : 'dark';
        document.documentElement.setAttribute('data-theme', next);
        try {
          localStorage.setItem('skyreserve_theme', next);
        } catch {}
        this.updateThemeUI(next);
        window.dispatchEvent(new CustomEvent('themechange', { detail: { theme: next } }));
      });
    });

    const logoutButtons = this.container.querySelectorAll('.btn-logout');
    logoutButtons.forEach(btn => {
      btn.addEventListener('click', () => this.handleLogout());
    });

    const voiceButtons = this.container.querySelectorAll('.btn-voice-assistant-toggle');
    voiceButtons.forEach(btn => {
      btn.addEventListener('click', () => {
        const newState = speechService.toggle();
        this.updateVoiceToggleUI(newState);

        if (newState) {
          toast.success(i18n.t('nav.voiceEnabled'), i18n.t('nav.voiceToastTitle'));
          speechService.speak(i18n.t('nav.voiceEnabled'), {
            force: true,
            lang: i18n.getLanguage() === 'en' ? 'en-US' : 'az-AZ'
          });
        } else {
          toast.info(i18n.t('nav.voiceDisabled'), i18n.t('nav.voiceToastTitle'));
          speechService.stop();
        }
      });
    });
  }

  updateThemeUI(theme) {
    const isDark = theme === 'dark';
    const themeButtons = this.container.querySelectorAll('.btn-nav-theme');
    themeButtons.forEach(btn => {
      // The label is hidden on tablet widths, so the button also needs an aria-label
      btn.setAttribute('title', i18n.t(isDark ? 'nav.themeLight' : 'nav.themeDark'));
      btn.setAttribute('aria-label', i18n.t(isDark ? 'nav.themeLight' : 'nav.themeDark'));
      const icon = btn.querySelector('.theme-icon');
      if (icon) icon.textContent = isDark ? '☀️' : '🌙';
      const label = btn.querySelector('.theme-label');
      if (label) label.textContent = i18n.t(isDark ? 'nav.themeLightBtn' : 'nav.themeDarkBtn');
    });
  }

  updateVoiceToggleUI(isActive) {
    const voiceButtons = this.container.querySelectorAll('.btn-voice-assistant-toggle');
    voiceButtons.forEach(btn => {
      btn.classList.toggle('is-active', isActive);
      btn.setAttribute('aria-pressed', String(isActive));
      const voiceTitle = i18n.t(isActive ? 'nav.voiceTitleActive' : 'nav.voiceTitleMuted');
      btn.setAttribute('title', voiceTitle);
      btn.setAttribute('aria-label', voiceTitle);

      const icon = btn.querySelector('.voice-assistant-icon');
      if (icon) icon.textContent = isActive ? '🔊' : '🔇';

      const label = btn.querySelector('.voice-assistant-label');
      if (label) label.textContent = i18n.t(isActive ? 'nav.voiceActive' : 'nav.voiceMuted');
    });
  }

  handleLogout() {
    http.clearAuth();
    window.dispatchEvent(new CustomEvent('auth:logout'));
    window.location.href = 'index.html';
  }

  init() {
    this.render();

    // Re-render when auth changes in another tab or component
    window.addEventListener('storage', (e) => {
      if (e.key === 'skyreserve_user' || e.key === 'skyreserve_token') {
        this.render();
      }
      if (e.key === 'skyreserve_voice_assistant') {
        this.updateVoiceToggleUI(speechService.isEnabled());
      }
      if (e.key === 'skyreserve_theme') {
        const theme = e.newValue || 'light';
        document.documentElement.setAttribute('data-theme', theme);
        this.updateThemeUI(theme);
      }
    });

    window.addEventListener('voiceAssistantToggle', (e) => {
      this.updateVoiceToggleUI(e.detail.enabled);
    });

    window.addEventListener('themechange', (e) => {
      this.updateThemeUI(e.detail.theme);
    });

    window.addEventListener('auth:login', () => this.render());
    window.addEventListener('auth:logout', () => this.render());
    window.addEventListener('languagechange', () => this.render());
  }
}

function getCurrentTheme() {
  try {
    const stored = localStorage.getItem('skyreserve_theme');
    if (stored === 'dark' || stored === 'light') return stored;
    return document.documentElement.getAttribute('data-theme') || 'light';
  } catch {
    return 'light';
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

export function initNavbar(containerSelector = '#navbar-container') {
  ensureSkyAssistantLoaded();
  return new NavbarComponent(containerSelector);
}

function ensureSkyAssistantLoaded() {
  try {
    if (!document.querySelector('link[href*="skyAssistant.css"]')) {
      const link = document.createElement('link');
      link.rel = 'stylesheet';
      link.href = 'css/skyAssistant.css?v=0.3';
      document.head.appendChild(link);
    }
    import('./skyAssistant.js?v=0.4').then(module => {
      module.initSkyAssistant();
    }).catch(err => {
      console.warn('SkyAssistant initialization deferred:', err);
    });
  } catch (e) {
    // Graceful fallback
  }
}
