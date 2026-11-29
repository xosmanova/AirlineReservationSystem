/**
 * SkyReserve - HTTP Client Module
 * Wraps native fetch with automatic Bearer token injection, ApiResponse<T> unwrapping,
 * 401 Unauthorized handling with redirect to login, and robust error formatting.
 */

export class HttpError extends Error {
  constructor(message, statusCode, errors = null, rawData = null) {
    super(message);
    this.name = 'HttpError';
    this.statusCode = statusCode;
    this.errors = errors;
    this.rawData = rawData;
  }
}

class HttpClient {
  /**
   * Retrieves the current access token from localStorage.
   */
  getToken() {
    return localStorage.getItem('skyreserve_token');
  }

  /**
   * Stores access and refresh tokens.
   */
  setTokens(accessToken, refreshToken = null) {
    if (accessToken) {
      localStorage.setItem('skyreserve_token', accessToken);
    }
    if (refreshToken) {
      localStorage.setItem('skyreserve_refresh_token', refreshToken);
    }
  }

  /**
   * Removes all auth tokens and stored user information.
   */
  clearAuth() {
    localStorage.removeItem('skyreserve_token');
    localStorage.removeItem('skyreserve_refresh_token');
    localStorage.removeItem('skyreserve_user');
  }

  /**
   * Core request dispatcher.
   */
  async request(url, options = {}) {
    const headers = new Headers(options.headers || {});

    // Set JSON content-type by default unless body is FormData
    if (!(options.body instanceof FormData) && !headers.has('Content-Type')) {
      headers.set('Content-Type', 'application/json');
    }

    // Attach Authorization header if token exists
    const token = this.getToken();
    if (token && !headers.has('Authorization')) {
      headers.set('Authorization', `Bearer ${token}`);
    }

    const config = {
      ...options,
      headers
    };

    let response;
    try {
      response = await fetch(url, config);
    } catch (networkError) {
      throw new HttpError(
        'Serverlə əlaqə qurmaq mümkün olmadı. Zəhmət olmasa internet bağlantınızı və ya serveri yoxlayın.',
        0,
        null,
        networkError
      );
    }

    // Handle 401 Unauthorized globally
    if (response.status === 401) {
      this.clearAuth();
      window.dispatchEvent(new CustomEvent('auth:unauthorized'));

      // If page is not login or register, redirect with returnUrl
      const currentPath = window.location.pathname.toLowerCase();
      if (!currentPath.endsWith('login.html') && !currentPath.endsWith('register.html')) {
        const returnUrl = encodeURIComponent(window.location.pathname + window.location.search);
        window.location.href = `login.html?returnUrl=${returnUrl}`;
      }

      throw new HttpError('İstifadəçi sessiyası bitib. Zəhmət olmasa yenidən daxil olun.', 401);
    }

    // Parse response body
    let responseData = null;
    const contentType = response.headers.get('content-type') || '';
    if (contentType.includes('application/json')) {
      try {
        responseData = await response.json();
      } catch {
        responseData = null;
      }
    } else {
      responseData = await response.text();
    }

    // Handle non-OK HTTP statuses (400, 403, 404, 409, 500, 502)
    if (!response.ok) {
      let errorMessage = 'Gözlənilməz xəta baş verdi.';
      let errors = null;

      if (responseData && typeof responseData === 'object') {
        errorMessage = responseData.message || responseData.title || errorMessage;
        errors = responseData.errors || null;
      } else if (typeof responseData === 'string' && responseData.length > 0) {
        errorMessage = responseData;
      }

      throw new HttpError(errorMessage, response.status, errors, responseData);
    }

    // Standard backend response structure: ApiResponse<T> { success, data, message, statusCode, errors }
    if (responseData && typeof responseData === 'object' && 'data' in responseData) {
      return responseData.data;
    }

    return responseData;
  }

  get(url, options = {}) {
    return this.request(url, { ...options, method: 'GET' });
  }

  post(url, body = null, options = {}) {
    return this.request(url, {
      ...options,
      method: 'POST',
      body: body instanceof FormData ? body : JSON.stringify(body)
    });
  }

  put(url, body = null, options = {}) {
    return this.request(url, {
      ...options,
      method: 'PUT',
      body: body instanceof FormData ? body : JSON.stringify(body)
    });
  }

  del(url, options = {}) {
    return this.request(url, { ...options, method: 'DELETE' });
  }

  delete(url, options = {}) {
    return this.del(url, options);
  }

  /**
   * Fetches a binary blob (e.g. PDF file) with Authorization header attached
   */
  async getBlob(url) {
    const headers = new Headers();
    const token = this.getToken();
    if (token) {
      headers.set('Authorization', `Bearer ${token}`);
    }

    const response = await fetch(url, {
      method: 'GET',
      headers
    });

    if (response.status === 401) {
      this.clearAuth();
      window.dispatchEvent(new CustomEvent('auth:unauthorized'));
      const currentPath = window.location.pathname.toLowerCase();
      if (!currentPath.endsWith('login.html') && !currentPath.endsWith('register.html')) {
        const returnUrl = encodeURIComponent(window.location.pathname + window.location.search);
        window.location.href = `login.html?returnUrl=${returnUrl}`;
      }
      throw new HttpError('İstifadəçi sessiyası bitib. Zəhmət olmasa yenidən daxil olun.', 401);
    }

    if (!response.ok) {
      let errorMessage = 'Fayl yüklənərkən xəta baş verdi.';
      try {
        const errJson = await response.json();
        errorMessage = errJson.message || errorMessage;
      } catch {
        // ignore
      }
      throw new HttpError(errorMessage, response.status);
    }

    return await response.blob();
  }
}

export const http = new HttpClient();

/**
 * Triggers a native browser file download for a protected binary endpoint.
 */
export async function downloadFile(url, defaultFileName = 'boarding-pass.pdf') {
  const blob = await http.getBlob(url);
  const blobUrl = window.URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = blobUrl;
  link.download = defaultFileName;
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  window.URL.revokeObjectURL(blobUrl);
}
