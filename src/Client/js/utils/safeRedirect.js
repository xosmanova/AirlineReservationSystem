/**
 * Safe post-login/register redirect target.
 * Accepts only same-origin relative paths: the value must start with "/" and must not
 * contain "//" (protocol-relative URL), ":" (scheme such as javascript: or https:),
 * a backslash (browsers treat "/\evil.com" like "//evil.com") or control/whitespace
 * characters (browsers strip tabs and newlines, which could rebuild "//").
 * Anything else falls back to index.html.
 */

const FALLBACK_URL = 'index.html';

/**
 * @param {string|null|undefined} returnUrl Already-decoded value (URLSearchParams.get decodes it once).
 * @returns {string} The same path when it is safe, otherwise index.html.
 */
export function getSafeReturnUrl(returnUrl) {
  if (typeof returnUrl !== 'string' || returnUrl.length === 0) return FALLBACK_URL;

  const isRelativePath = returnUrl.startsWith('/')
    && !returnUrl.includes('//')
    && !returnUrl.includes(':')
    && !returnUrl.includes('\\')
    && !/[\s\u0000-\u001f\u007f]/.test(returnUrl);

  return isRelativePath ? returnUrl : FALLBACK_URL;
}

/**
 * Reads ?returnUrl= from the current page and navigates to it when safe, otherwise to index.html.
 */
export function redirectToReturnUrl() {
  const params = new URLSearchParams(window.location.search);
  window.location.href = getSafeReturnUrl(params.get('returnUrl'));
}
