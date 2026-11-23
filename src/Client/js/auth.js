/**
 * SkyReserve - Authentication Service
 * Manages user session, JWT storage, registration, login, and authorization state.
 */

import { http } from './api/http.js';
import { API_CONFIG } from './api/config.js';

export const auth = {
  /**
   * Authenticates user credentials via POST /api/v1/auth/login.
   * Stores access token and user metadata in localStorage on success.
   * Dispatches 'auth:login' event.
   * @param {string} email
   * @param {string} password
   * @returns {Promise<object>} AuthResponseDto { accessToken, expiresAtUtc, user }
   */
  async login(email, password) {
    const payload = {
      email: email.trim(),
      password
    };

    const response = await http.post(API_CONFIG.ENDPOINTS.LOGIN, payload);

    if (response && response.accessToken) {
      http.setTokens(response.accessToken);
      if (response.user) {
        localStorage.setItem('skyreserve_user', JSON.stringify(response.user));
      }

      window.dispatchEvent(
        new CustomEvent('auth:login', {
          detail: response.user || null
        })
      );
    }

    return response;
  },

  /**
   * Registers a new customer account via POST /api/v1/auth/register.
   * Stores access token and user metadata in localStorage on success.
   * Dispatches 'auth:login' event.
   * @param {{ email: string, password: string, firstName: string, lastName: string }} userData
   * @returns {Promise<object>} AuthResponseDto { accessToken, expiresAtUtc, user }
   */
  async register(userData) {
    const payload = {
      email: userData.email.trim(),
      password: userData.password,
      firstName: userData.firstName.trim(),
      lastName: userData.lastName.trim()
    };

    const response = await http.post(API_CONFIG.ENDPOINTS.REGISTER, payload);

    if (response && response.accessToken) {
      http.setTokens(response.accessToken);
      if (response.user) {
        localStorage.setItem('skyreserve_user', JSON.stringify(response.user));
      }

      window.dispatchEvent(
        new CustomEvent('auth:login', {
          detail: response.user || null
        })
      );
    }

    return response;
  },

  /**
   * Logs out the current user by clearing tokens and stored session.
   * Dispatches 'auth:logout' event and optionally redirects.
   * @param {string|null} redirectUrl
   */
  logout(redirectUrl = 'index.html') {
    http.clearAuth();
    window.dispatchEvent(new CustomEvent('auth:logout'));
    if (redirectUrl) {
      window.location.href = redirectUrl;
    }
  },

  /**
   * Gets the currently stored user profile object.
   * @returns {{ id: string, email: string, firstName: string, lastName: string, roles: string[] }|null}
   */
  getUser() {
    try {
      const raw = localStorage.getItem('skyreserve_user');
      return raw ? JSON.parse(raw) : null;
    } catch {
      return null;
    }
  },

  /**
   * Checks if an access token exists.
   * @returns {boolean}
   */
  isAuthenticated() {
    const token = http.getToken();
    return Boolean(token && token.trim().length > 0);
  },

  /**
   * Checks if the authenticated user has the Admin role.
   * @returns {boolean}
   */
  isAdmin() {
    const user = this.getUser();
    return Boolean(user && user.roles && user.roles.includes('Admin'));
  },

  /**
   * Guards a page requiring authentication. Redirects to login if not authenticated.
   * @param {string} [customReturnUrl]
   */
  requireAuth(customReturnUrl = null) {
    if (!this.isAuthenticated()) {
      const target = customReturnUrl || (window.location.pathname + window.location.search);
      const encoded = encodeURIComponent(target);
      window.location.href = `login.html?returnUrl=${encoded}`;
      return false;
    }
    return true;
  }
};
