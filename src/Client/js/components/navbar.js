/**
 * SkyReserve - Navbar Component
 * Renders consistent, accessible navigation with authentication state.
 */

import { http } from '../api/http.js';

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

    const isFlights = currentPath.endsWith('index.html') || currentPath.endsWith('/') || currentPath === '';
    const isMyTrips = currentPath.endsWith('my-trips.html');

    const authHtml = user
      ? `
        <div class="user-pill">
          <span class="user-avatar" aria-hidden="true">${(user.firstName || user.email || 'U')[0]}</span>
          <span class="user-name">${escapeHtml(user.firstName || '')} ${escapeHtml(user.lastName || '')}</span>
          ${user.roles && user.roles.includes('Admin') ? '<span class="badge badge-warning">Admin</span>' : ''}
        </div>
        <button type="button" class="btn btn-outline btn-sm btn-logout" id="btn-logout" title="Sistemdən çıxış">
          Çıxış
        </button>
      `
      : `
        <a href="login.html" class="btn btn-ghost btn-sm">Giriş</a>
        <a href="register.html" class="btn btn-primary btn-sm">Qeydiyyat</a>
      `;

    const drawerAuthHtml = user
      ? `
        <div class="user-pill" style="align-self: flex-start; margin-bottom: var(--space-2);">
          <span class="user-avatar" aria-hidden="true">${(user.firstName || user.email || 'U')[0]}</span>
          <span class="user-name">${escapeHtml(user.firstName || '')} ${escapeHtml(user.lastName || '')}</span>
        </div>
        <button type="button" class="btn btn-danger btn-block btn-logout">Çıxış</button>
      `
      : `
        <a href="login.html" class="btn btn-outline btn-block" style="color: #ffffff; border-color: rgba(255,255,255,0.4);">Giriş</a>
        <a href="register.html" class="btn btn-primary btn-block">Qeydiyyat</a>
      `;

    this.container.innerHTML = `
      <header class="navbar">
        <div class="container">
          <a href="index.html" class="navbar-brand">
            <span class="plane-icon" aria-hidden="true">✈️</span>
            <span>SkyReserve</span>
          </a>

          <nav class="navbar-nav" aria-label="Əsas naviqasiya">
            <a href="index.html" class="nav-link ${isFlights ? 'active' : ''}">Uçuşlar</a>
            <a href="my-trips.html" class="nav-link ${isMyTrips ? 'active' : ''}">Biletlərim</a>
          </nav>

          <div class="navbar-auth">
            ${authHtml}
          </div>

          <button class="navbar-toggle" aria-expanded="false" aria-label="Menyunu aç" id="navbar-toggle">
            <span></span>
            <span></span>
            <span></span>
          </button>
        </div>

        <div class="navbar-drawer" id="navbar-drawer" aria-hidden="true">
          <a href="index.html" class="nav-link ${isFlights ? 'active' : ''}">Uçuşlar</a>
          <a href="my-trips.html" class="nav-link ${isMyTrips ? 'active' : ''}">Biletlərim</a>
          <div class="drawer-auth">
            ${drawerAuthHtml}
          </div>
        </div>
      </header>
    `;

    this.bindEvents();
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

    const logoutButtons = this.container.querySelectorAll('.btn-logout');
    logoutButtons.forEach(btn => {
      btn.addEventListener('click', () => this.handleLogout());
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
    });

    window.addEventListener('auth:login', () => this.render());
    window.addEventListener('auth:logout', () => this.render());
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
  return new NavbarComponent(containerSelector);
}
