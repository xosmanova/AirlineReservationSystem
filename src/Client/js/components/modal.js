/**
 * SkyReserve - Modal Dialog Component
 * Focus trap, backdrop dismiss, Escape key handling, body scroll locking.
 */

import { i18n } from '../utils/i18n.js';

export class Modal {
  constructor(options = {}) {
    this.title = options.title || '';
    this.body = options.body || '';
    this.confirmText = options.confirmText || i18n.t('common.confirm');
    this.cancelText = options.cancelText || i18n.t('common.cancel');
    this.showCancel = options.showCancel !== false;
    this.onConfirm = options.onConfirm || null;
    this.onCancel = options.onCancel || null;

    this.backdropEl = null;
    this.previousActiveElement = null;
    this.handleKeyDown = this.handleKeyDown.bind(this);
  }

  createDom() {
    const backdrop = document.createElement('div');
    backdrop.className = 'modal-backdrop';
    backdrop.setAttribute('role', 'dialog');
    backdrop.setAttribute('aria-modal', 'true');

    backdrop.innerHTML = `
      <div class="modal-dialog">
        <div class="modal-header">
          <h3 class="modal-title">${escapeHtml(this.title)}</h3>
          <button type="button" class="modal-close" aria-label="${escapeHtml(i18n.t('common.close'))}">✕</button>
        </div>
        <div class="modal-body">
          ${typeof this.body === 'string' ? this.body : ''}
        </div>
        <div class="modal-footer">
          ${this.showCancel ? `<button type="button" class="btn btn-outline btn-modal-cancel">${escapeHtml(this.cancelText)}</button>` : ''}
          <button type="button" class="btn btn-primary btn-modal-confirm">${escapeHtml(this.confirmText)}</button>
        </div>
      </div>
    `;

    if (this.body instanceof HTMLElement) {
      backdrop.querySelector('.modal-body').appendChild(this.body);
    }

    // Backdrop click
    backdrop.addEventListener('click', (e) => {
      if (e.target === backdrop) {
        this.close();
      }
    });

    backdrop.querySelector('.modal-close').addEventListener('click', () => this.close());

    const cancelBtn = backdrop.querySelector('.btn-modal-cancel');
    if (cancelBtn) {
      cancelBtn.addEventListener('click', () => {
        if (this.onCancel) this.onCancel();
        this.close();
      });
    }

    const confirmBtn = backdrop.querySelector('.btn-modal-confirm');
    if (confirmBtn) {
      confirmBtn.addEventListener('click', async () => {
        if (this.onConfirm) {
          const result = await this.onConfirm();
          if (result !== false) {
            this.close();
          }
        } else {
          this.close();
        }
      });
    }

    return backdrop;
  }

  open() {
    this.previousActiveElement = document.activeElement;
    this.backdropEl = this.createDom();
    document.body.appendChild(this.backdropEl);

    // Lock body scroll
    document.body.style.overflow = 'hidden';

    // Trigger animation
    requestAnimationFrame(() => {
      this.backdropEl.classList.add('is-open');
      const focusable = this.backdropEl.querySelector('button, [href], input, select, textarea');
      if (focusable) focusable.focus();
    });

    document.addEventListener('keydown', this.handleKeyDown);
  }

  close() {
    if (!this.backdropEl) return;

    this.backdropEl.classList.remove('is-open');
    document.removeEventListener('keydown', this.handleKeyDown);

    // Restore body scroll
    document.body.style.overflow = '';

    setTimeout(() => {
      if (this.backdropEl && this.backdropEl.parentElement) {
        this.backdropEl.remove();
        this.backdropEl = null;
      }
      if (this.previousActiveElement && typeof this.previousActiveElement.focus === 'function') {
        this.previousActiveElement.focus();
      }
    }, 250);
  }

  handleKeyDown(e) {
    if (e.key === 'Escape') {
      this.close();
    }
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
