/**
 * SkyReserve - Live Flight Tracking Script
 * Leaflet.js + OpenStreetMap integration with real-time 5s telemetry polling,
 * spherical great-circle arc polyline, plane rotation, recenter, and speech announcement.
 */

import { initNavbar } from './components/navbar.js';
import { http } from './api/http.js';
import { API_CONFIG } from './api/config.js';
import { speechService } from './utils/speechSynthesis.js';
import { toast } from './components/toast.js';
import { i18n } from './utils/i18n.js';

const POLL_INTERVAL = 5000; // 5 seconds polling interval as per PLAN.md
let map = null;
let tileLayer = null;
let planeMarker = null;
let routeLine = null;
let depMarker = null;
let arrMarker = null;

let currentTelemetry = null;
let pollTimer = null;
let selectedFlightId = null;

// Initialize Page
document.addEventListener('DOMContentLoaded', async () => {
  initNavbar('#navbar-container');
  // Applies data-i18n texts and the tab title for the saved language on first load
  i18n.init();
  // setLanguage has already applied data-i18n; the HUD values are built in JS, so redraw them
  window.addEventListener('languagechange', () => {
    if (currentTelemetry) updateHud(currentTelemetry);
  });

  const urlParams = new URLSearchParams(window.location.search);
  const flightIdParam = urlParams.get('flightId');
  if (flightIdParam) {
    selectedFlightId = parseInt(flightIdParam, 10);
  }

  initMap();
  bindControls();
  await loadFlightOptions();

  if (selectedFlightId) {
    startTracking(selectedFlightId);
  } else {
    // Select first available flight from dropdown
    const select = document.getElementById('flight-select');
    if (select && select.value) {
      selectedFlightId = parseInt(select.value, 10);
      startTracking(selectedFlightId);
    }
  }

  // Resilient tab visibility management to conserve battery and CPU
  document.addEventListener('visibilitychange', () => {
    if (document.hidden) {
      stopPolling();
    } else {
      if (selectedFlightId) {
        fetchTelemetry(selectedFlightId);
        startPolling();
      }
    }
  });
});

/**
 * Initializes Leaflet map with responsive bounds and dynamic dark/light tiles.
 */
function initMap() {
  const mapContainer = document.getElementById('tracking-map');
  if (!mapContainer || typeof L === 'undefined') return;

  // Default centered roughly over Eurasia (Baku / Istanbul / London corridor)
  map = L.map('tracking-map', {
    zoomControl: false,
    attributionControl: true
  }).setView([41.0, 39.0], 5);

  L.control.zoom({ position: 'bottomright' }).addTo(map);

  updateMapTheme();
  setTimeout(() => map?.invalidateSize(), 150);

  // Listen for global theme change
  const observer = new MutationObserver(() => updateMapTheme());
  observer.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
}

function updateMapTheme() {
  if (!map || tileLayer) return;

  tileLayer = L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 18,
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
  }).addTo(map);
}

// Selector shows flights that are in the air or depart within this window
const UPCOMING_WINDOW_MS = 3 * 60 * 60 * 1000;
// Flights that landed this recently are still listed
const LANDED_GRACE_MS = 30 * 60 * 1000;

/**
 * True when the flight is airborne, departs within UPCOMING_WINDOW_MS or landed within LANDED_GRACE_MS.
 */
function isTrackableNow(flight, now) {
  if (flight.status === 'Cancelled') return false;
  const dep = new Date(flight.departureTimeUtc).getTime();
  const arr = new Date(flight.arrivalTimeUtc).getTime();
  if (Number.isNaN(dep) || Number.isNaN(arr)) return false;
  return dep <= now + UPCOMING_WINDOW_MS && arr >= now - LANDED_GRACE_MS;
}

function showNoFlightsOption(select, key) {
  select.innerHTML = '';
  const opt = document.createElement('option');
  opt.value = '';
  // data-i18n keeps the message in step with a language switch
  opt.setAttribute('data-i18n', key);
  opt.textContent = i18n.t(key);
  opt.disabled = true;
  opt.selected = true;
  select.appendChild(opt);
}

/**
 * Loads flights that can be tracked now into the selector.
 * A flight opened via ?flightId= is kept in the list even outside the time window.
 */
async function loadFlightOptions() {
  const select = document.getElementById('flight-select');
  if (!select) return;

  try {
    const res = await http.get(`${API_CONFIG.BASE_URL}/api/v1/flights/all`);
    const rawList = Array.isArray(res) ? res : (res?.items || res?.data || []);

    const now = Date.now();
    const flights = rawList
      .filter(f => isTrackableNow(f, now) || f.id === selectedFlightId)
      .sort((a, b) => {
        // Live demo flight SKY-777 first, then by departure time
        if (a.flightNumber === 'SKY-777' && b.flightNumber !== 'SKY-777') return -1;
        if (b.flightNumber === 'SKY-777' && a.flightNumber !== 'SKY-777') return 1;
        return new Date(a.departureTimeUtc) - new Date(b.departureTimeUtc);
      });

    select.innerHTML = '';

    if (flights.length > 0) {
      flights.forEach(flight => {
        const opt = document.createElement('option');
        opt.value = flight.id;
        opt.textContent = `${flight.flightNumber} (${flight.departureAirport?.iataCode || 'GYD'} ➔ ${flight.arrivalAirport?.iataCode || 'IST'})`;
        if (selectedFlightId && flight.id === selectedFlightId) {
          opt.selected = true;
        }
        select.appendChild(opt);
      });
    } else {
      showNoFlightsOption(select, 'tracking.noFlights');
    }
  } catch (err) {
    console.warn('[Tracking] Failed to load flight list:', err);
    showNoFlightsOption(select, 'tracking.listFailed');
    toast.error(i18n.t('tracking.listFailedToast'));
  }
}

/**
 * Starts real-time tracking for a flight ID.
 */
function startTracking(flightId) {
  selectedFlightId = flightId;
  stopPolling();
  fetchTelemetry(flightId, true);
  startPolling();
}

function startPolling() {
  stopPolling();
  pollTimer = setInterval(() => {
    if (selectedFlightId && !document.hidden) {
      fetchTelemetry(selectedFlightId, false);
    }
  }, POLL_INTERVAL);
}

function stopPolling() {
  if (pollTimer) {
    clearInterval(pollTimer);
    pollTimer = null;
  }
}

/**
 * Fetches telemetry from GET /api/v1/tracking/flights/{id}
 */
async function fetchTelemetry(flightId, isInitial = false) {
  try {
    const res = await http.get(`${API_CONFIG.BASE_URL}/api/v1/tracking/flights/${flightId}`);
    const telemetry = res?.data || res;
    if (telemetry && telemetry.flightId) {
      currentTelemetry = telemetry;
      renderTelemetry(telemetry, isInitial);
    }
  } catch (err) {
    console.warn('[Tracking] Failed to fetch telemetry:', err);
  }
}

/**
 * Renders telemetry on the Leaflet map and updates the HUD.
 */
function renderTelemetry(data, isInitial) {
  updateHud(data);

  if (!map) return;

  const depLatLng = [data.departureLatitude, data.departureLongitude];
  const arrLatLng = [data.arrivalLatitude, data.arrivalLongitude];
  const currentLatLng = [data.currentLatitude, data.currentLongitude];

  // 1. Airport Markers
  if (!depMarker) {
    const depIcon = L.divIcon({
      className: 'airport-marker-icon',
      html: `<div class="airport-pin dep" title="${escapeHtml(data.departureAirportName)}">${escapeHtml(data.departureAirportCode)}</div>`,
      iconSize: [36, 36],
      iconAnchor: [18, 18]
    });
    depMarker = L.marker(depLatLng, { icon: depIcon }).addTo(map);
  } else {
    depMarker.setLatLng(depLatLng);
  }

  if (!arrMarker) {
    const arrIcon = L.divIcon({
      className: 'airport-marker-icon',
      html: `<div class="airport-pin arr" title="${escapeHtml(data.arrivalAirportName)}">${escapeHtml(data.arrivalAirportCode)}</div>`,
      iconSize: [36, 36],
      iconAnchor: [18, 18]
    });
    arrMarker = L.marker(arrLatLng, { icon: arrIcon }).addTo(map);
  } else {
    arrMarker.setLatLng(arrLatLng);
  }

  // 2. Flight Path Polyline (Great-circle arc points)
  if (data.routeCoordinates && data.routeCoordinates.length > 0) {
    const latLngs = data.routeCoordinates.map(p => [p.latitude, p.longitude]);
    if (!routeLine) {
      routeLine = L.polyline(latLngs, {
        color: '#00a8ff',
        weight: 3,
        opacity: 0.85,
        dashArray: '6, 8',
        smoothFactor: 1
      }).addTo(map);
    } else {
      routeLine.setLatLngs(latLngs);
    }
  }

  // 3. Airplane Marker with dynamic bearing rotation
  const planeSvg = `
    <div class="plane-marker-inner" style="transform: rotate(${data.bearing}deg);">
      <svg class="plane-marker-svg" viewBox="0 0 24 24">
        <path d="M21 16v-2l-8-5V3.5c0-.83-.67-1.5-1.5-1.5S10 2.67 10 3.5V9l-8 5v2l8-2.5V19l-2 1.5V22l3.5-1 3.5 1v-1.5L13 19v-5.5l8 2.5z"/>
      </svg>
    </div>
  `;

  if (!planeMarker) {
    const planeIcon = L.divIcon({
      className: 'plane-marker-icon',
      html: planeSvg,
      iconSize: [44, 44],
      iconAnchor: [22, 22]
    });
    planeMarker = L.marker(currentLatLng, { icon: planeIcon }).addTo(map);
  } else {
    planeMarker.setLatLng(currentLatLng);
    const inner = planeMarker.getElement()?.querySelector('.plane-marker-inner');
    if (inner) {
      inner.style.transform = `rotate(${data.bearing}deg)`;
    }
  }

  // On first load, fit view to route
  if (isInitial) {
    const bounds = L.latLngBounds([depLatLng, arrLatLng]);
    map.fitBounds(bounds, { padding: [80, 80] });
  }
}

/**
 * Updates floating HUD elements with live flight numbers.
 */
function updateHud(data) {
  const flightNumberEl = document.getElementById('hud-flight-number');
  const airlineEl = document.getElementById('hud-airline');
  const statusEl = document.getElementById('hud-status');
  const depCodeEl = document.getElementById('hud-dep-code');
  const depCityEl = document.getElementById('hud-dep-city');
  const arrCodeEl = document.getElementById('hud-arr-code');
  const arrCityEl = document.getElementById('hud-arr-city');
  const progressFillEl = document.getElementById('hud-progress-fill');
  const progressTextEl = document.getElementById('hud-progress-text');
  const altitudeEl = document.getElementById('hud-altitude');
  const speedEl = document.getElementById('hud-speed');
  const remainingTimeEl = document.getElementById('hud-remaining-time');
  const remainingDistEl = document.getElementById('hud-remaining-dist');

  if (flightNumberEl) flightNumberEl.textContent = data.flightNumber;
  if (airlineEl) airlineEl.textContent = data.airlineName;

  if (statusEl) {
    statusEl.className = 'tracking-status-badge';
    if (data.status === 'EnRoute') {
      statusEl.classList.add('status-enroute');
      statusEl.textContent = i18n.t('tracking.statusEnRoute');
    } else if (data.status === 'Scheduled') {
      statusEl.classList.add('status-scheduled');
      statusEl.textContent = i18n.t('tracking.statusScheduled');
    } else if (data.status === 'Landed') {
      statusEl.classList.add('status-landed');
      statusEl.textContent = i18n.t('tracking.statusLanded');
    } else {
      statusEl.classList.add('status-cancelled');
      statusEl.textContent = i18n.t('tracking.statusCancelled');
    }
  }

  if (depCodeEl) depCodeEl.textContent = data.departureAirportCode;
  if (depCityEl) depCityEl.textContent = data.departureCity;
  if (arrCodeEl) arrCodeEl.textContent = data.arrivalAirportCode;
  if (arrCityEl) arrCityEl.textContent = data.arrivalCity;

  if (progressFillEl) progressFillEl.style.width = `${data.progressPercentage}%`;
  if (progressTextEl) progressTextEl.textContent = `${data.progressPercentage}%`;

  if (altitudeEl) altitudeEl.textContent = `${Math.round(data.altitudeMeters).toLocaleString()} m`;
  if (speedEl) speedEl.textContent = i18n.tf('tracking.speedValue', { speed: Math.round(data.speedKmh) });

  if (remainingTimeEl) {
    const hours = Math.floor(data.remainingMinutes / 60);
    const mins = data.remainingMinutes % 60;
    remainingTimeEl.textContent = hours > 0
      ? i18n.tf('tracking.hoursMinutes', { h: hours, m: mins })
      : i18n.tf('tracking.minutesOnly', { m: mins });
  }

  if (remainingDistEl) remainingDistEl.textContent = `${Math.round(data.remainingDistanceKm).toLocaleString()} km`;
}

/**
 * Binds button controls: Recenter and Speech Announcement.
 */
function bindControls() {
  const btnRecenter = document.getElementById('btn-recenter');
  if (btnRecenter) {
    btnRecenter.addEventListener('click', () => {
      if (currentTelemetry && map) {
        map.setView([currentTelemetry.currentLatitude, currentTelemetry.currentLongitude], 7, { animate: true });
        toast.info(i18n.t('tracking.recentered'));
      }
    });
  }

  const btnSpeak = document.getElementById('btn-speak-telemetry');
  if (btnSpeak) {
    btnSpeak.addEventListener('click', () => {
      speakCurrentTelemetry();
    });
  }

  const flightSelect = document.getElementById('flight-select');
  if (flightSelect) {
    flightSelect.addEventListener('change', (e) => {
      const newId = parseInt(e.target.value, 10);
      if (newId) {
        startTracking(newId);
      }
    });
  }
}

/**
 * Speaks current flight status via Web Speech API in the current language.
 */
function speakCurrentTelemetry() {
  if (!currentTelemetry) {
    toast.warning(i18n.t('tracking.noTelemetry'));
    return;
  }

  const t = currentTelemetry;
  let text = '';

  if (t.status === 'EnRoute') {
    text = i18n.tf('tracking.voiceEnRoute', {
      flight: t.flightNumber,
      city: t.arrivalCity,
      minutes: t.remainingMinutes,
      altitude: Math.round(t.altitudeMeters),
      speed: Math.round(t.speedKmh)
    });
  } else if (t.status === 'Scheduled') {
    text = i18n.tf('tracking.voiceScheduled', { flight: t.flightNumber, city: t.departureCity });
  } else if (t.status === 'Landed') {
    text = i18n.tf('tracking.voiceLanded', { flight: t.flightNumber, city: t.arrivalCity });
  } else {
    text = i18n.tf('tracking.voiceCancelled', { flight: t.flightNumber });
  }

  const lang = i18n.getLanguage() === 'en' ? 'en-US' : 'az-AZ';
  const spoke = speechService.speak(text, { lang, force: true });
  if (spoke) {
    toast.success(i18n.t('tracking.speaking'));
  } else {
    toast.warning(i18n.t('tracking.speechUnsupported'));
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
