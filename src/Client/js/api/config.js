/**
 * SkyReserve - API Configuration
 * Centralized API endpoints and base URL.
 */

const API_BASE_URL = window.APP_CONFIG?.API_BASE_URL || 'http://localhost:5000';

export const API_CONFIG = {
  BASE_URL: API_BASE_URL,
  ADMIN_URL: window.APP_CONFIG?.ADMIN_URL || 'http://localhost:5068',
  ENDPOINTS: {
    // Auth
    LOGIN: `${API_BASE_URL}/api/v1/auth/login`,
    REGISTER: `${API_BASE_URL}/api/v1/auth/register`,
    REFRESH_TOKEN: `${API_BASE_URL}/api/v1/auth/refresh-token`,
    REVOKE_TOKEN: `${API_BASE_URL}/api/v1/auth/revoke-token`,

    // Flights & Search
    FLIGHTS_SEARCH: `${API_BASE_URL}/api/v1/flights/search`,
    ROUTE_PRICES: `${API_BASE_URL}/api/v1/flights/route-prices`,
    FLIGHTS: `${API_BASE_URL}/api/v1/flights`,
    FLIGHT_DETAILS: (id) => `${API_BASE_URL}/api/v1/flights/${id}`,
    SEAT_MAP: (id) => `${API_BASE_URL}/api/v1/flights/${id}/seatmap`,
    SEAT_MAP_STATUS: (id) => `${API_BASE_URL}/api/v1/flights/${id}/seatmap/status`,
    QUOTE: (id) => `${API_BASE_URL}/api/v1/flights/${id}/quote`,
    SEAT_HOLDS: (id) => `${API_BASE_URL}/api/v1/flights/${id}/holds`,
    MY_HOLDS: (id) => `${API_BASE_URL}/api/v1/flights/${id}/holds/mine`,

    // Bookings & Checkout
    CHECKOUT: `${API_BASE_URL}/api/v1/bookings/checkout`,
    MY_BOOKINGS: `${API_BASE_URL}/api/v1/bookings/my`,
    BOOKING_DETAILS: (id) => `${API_BASE_URL}/api/v1/bookings/${id}`,
    BOOKING_BY_PNR: `${API_BASE_URL}/api/v1/bookings/pnr`,
    BOARDING_PASS: (id, ticketId = null) =>
      ticketId
        ? `${API_BASE_URL}/api/v1/bookings/${id}/boarding-pass?ticketId=${ticketId}`
        : `${API_BASE_URL}/api/v1/bookings/${id}/boarding-pass`,
    CANCEL_PREVIEW: (id) => `${API_BASE_URL}/api/v1/bookings/${id}/cancel-preview`,
    CANCEL_BOOKING: (id) => `${API_BASE_URL}/api/v1/bookings/${id}/cancel`,

    // Reference Data
    AIRPORTS: `${API_BASE_URL}/api/v1/airports`,
    AIRLINES: `${API_BASE_URL}/api/v1/airlines`,

    // AI Concierge
    AI_CHAT: `${API_BASE_URL}/api/v1/ai/chat`,

    // Reviews & Testimonials
    REVIEWS_APPROVED: `${API_BASE_URL}/api/v1/reviews/approved`,
    CREATE_REVIEW: `${API_BASE_URL}/api/v1/reviews`
  }
};
