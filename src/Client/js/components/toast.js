/**
 * SkyReserve - Toast Notification Service
 * Programmatic toast dispatch with auto-dismiss and accessibility support.
 */

import { i18n } from '../utils/i18n.js';

// More than this and the stack grows down over the page content
const MAX_VISIBLE_TOASTS = 3;

class ToastService {
  constructor() {
    this.container = null;
    this.ensureContainer();
  }

  ensureContainer() {
    this.container = document.getElementById('toast-container');
    if (!this.container) {
      this.container = document.createElement('div');
      this.container.id = 'toast-container';
      this.container.setAttribute('aria-live', 'polite');
      document.body.appendChild(this.container);
    }
  }

  show(message, type = 'info', title = null, durationMs = 4000) {
    this.ensureContainer();

    const toast = document.createElement('div');
    toast.className = `toast toast-${type}`;
    toast.setAttribute('role', type === 'error' ? 'alert' : 'status');

    const icons = {
      success: '✓',
      error: '✕',
      warning: '⚠',
      info: 'ℹ'
    };

    const titles = {
      success: title || i18n.t('toast.success'),
      error: title || i18n.t('toast.error'),
      warning: title || i18n.t('toast.warning'),
      info: title || i18n.t('toast.info')
    };

    toast.innerHTML = `
      <span class="toast-icon" aria-hidden="true">${icons[type] || 'ℹ'}</span>
      <div class="toast-content">
        <div class="toast-title">${escapeHtml(titles[type])}</div>
        <div class="toast-message">${escapeHtml(message)}</div>
      </div>
      <button type="button" class="toast-close" aria-label="${escapeHtml(i18n.t('common.close'))}">✕</button>
    `;

    const closeBtn = toast.querySelector('.toast-close');
    const dismiss = () => {
      toast.classList.add('is-leaving');
      setTimeout(() => {
        if (toast.parentElement) {
          toast.remove();
        }
      }, 200);
    };

    closeBtn.addEventListener('click', dismiss);
    toast.dismiss = dismiss;

    if (durationMs > 0) {
      setTimeout(dismiss, durationMs);
    }

    // Drop the oldest toasts so at most MAX_VISIBLE_TOASTS stay visible
    const visible = Array.from(this.container.querySelectorAll('.toast:not(.is-leaving)'));
    visible.slice(0, Math.max(0, visible.length - MAX_VISIBLE_TOASTS + 1)).forEach(old => old.dismiss?.());

    this.container.appendChild(toast);
    return toast;
  }

  success(message, title = null, durationMs = 4000) {
    return this.show(message, 'success', title, durationMs);
  }

  error(message, title = null, durationMs = 5000) {
    return this.show(message, 'error', title, durationMs);
  }

  warning(message, title = null, durationMs = 4500) {
    return this.show(message, 'warning', title, durationMs);
  }

  info(message, title = null, durationMs = 4000) {
    return this.show(message, 'info', title, durationMs);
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

export const toast = new ToastService();
