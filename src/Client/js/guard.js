/**
 * SkyReserve - Authentication Guard (guard.js)
 * Conforms to taste-skill and PLAN.md Day 23 specification.
 * Automatically verifies user session; redirects unauthenticated visitors to login.html with returnUrl.
 */

import { auth } from './auth.js';

/**
 * Ensures user is authenticated. If not, redirects to login.html preserving the destination returnUrl.
 * @param {string|null} [customReturnUrl] Optional override for return destination.
 * @returns {boolean} True if authenticated, false if redirecting.
 */
export function requireAuth(customReturnUrl = null) {
  return auth.requireAuth(customReturnUrl);
}

/**
 * Checks if current user has an active session token.
 * @returns {boolean}
 */
export function isAuthenticated() {
  return auth.isAuthenticated();
}

/**
 * Returns the currently authenticated user profile or null.
 * @returns {object|null}
 */
export function getCurrentUser() {
  return auth.getUser();
}
