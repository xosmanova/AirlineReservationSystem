/**
 * Shared timezone and flight schedule formatting helpers for SkyReserve client pages.
 * Renders flight times in each airport's configured local timezone (e.g. "UTC+4", "UTC+0", "Asia/Baku").
 */

const MONTHS_AZ = [
  'Yanvar', 'Fevral', 'Mart', 'Aprel', 'May', 'İyun',
  'İyul', 'Avqust', 'Sentyabr', 'Oktyabr', 'Noyabr', 'Dekabr'
];

const MONTHS_EN = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December'
];

/**
 * Parses a UTC timestamp (Date or ISO string), appending 'Z' when offset info is omitted.
 * @param {Date|string|null|undefined} value
 * @returns {Date|null}
 */
export function parseUtcDate(value) {
  if (!value) return null;
  if (value instanceof Date) {
    return Number.isNaN(value.getTime()) ? null : value;
  }

  let raw = String(value).trim();
  if (!raw) return null;

  if (/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(?::\d{2}(?:\.\d+)?)?$/.test(raw)) {
    raw += 'Z';
  }

  const parsed = new Date(raw);
  return Number.isNaN(parsed.getTime()) ? null : parsed;
}

/**
 * Parses fixed UTC/GMT offset strings such as "UTC+4", "UTC-5", "UTC+0", "GMT+03:30", or "UTC".
 * @param {string|null|undefined} timeZone
 * @returns {{ minutes: number, normalizedLabel: string }|null}
 */
function parseFixedOffset(timeZone) {
  if (!timeZone || typeof timeZone !== 'string') return null;
  const trimmed = timeZone.trim();
  if (!trimmed) return null;

  if (/^(?:UTC|GMT)$/i.test(trimmed)) {
    return { minutes: 0, normalizedLabel: 'UTC+0' };
  }

  const match = trimmed.match(/^(?:UTC|GMT)?\s*([+-])\s*(\d{1,2})(?::?(\d{2}))?$/i);
  if (!match) return null;

  const hours = parseInt(match[2], 10);
  const mins = match[3] ? parseInt(match[3], 10) : 0;
  if (Number.isNaN(hours) || Number.isNaN(mins) || hours > 14 || mins >= 60) {
    return null;
  }

  const sign = match[1] === '-' ? -1 : 1;
  const totalMinutes = sign * (hours * 60 + mins);
  const normalizedLabel = mins === 0
    ? `UTC${sign < 0 ? '-' : '+'}${hours}`
    : `UTC${sign < 0 ? '-' : '+'}${hours}:${String(mins).padStart(2, '0')}`;

  return { minutes: totalMinutes, normalizedLabel };
}

function getDatePartsInTimeZone(utcValue, timeZone) {
  const date = parseUtcDate(utcValue);
  if (!date) return null;

  const fixed = parseFixedOffset(timeZone);
  if (fixed) {
    const shifted = new Date(date.getTime() + fixed.minutes * 60000);
    return {
      year: shifted.getUTCFullYear(),
      monthIndex: shifted.getUTCMonth(),
      day: shifted.getUTCDate(),
      hour: shifted.getUTCHours(),
      minute: shifted.getUTCMinutes(),
      tzLabel: fixed.normalizedLabel,
      isAirportLocal: true
    };
  }

  const trimmed = typeof timeZone === 'string' ? timeZone.trim() : '';
  if (trimmed) {
    try {
      const parts = extractIntlParts(date, trimmed);
      return { ...parts, tzLabel: trimmed, isAirportLocal: true };
    } catch {
      // Fall through to Baku fallback
    }
  }

  const fallbackParts = extractIntlParts(date, 'Asia/Baku');
  return { ...fallbackParts, tzLabel: 'UTC+4', isAirportLocal: false };
}

function extractIntlParts(date, ianaZone) {
  const formatter = new Intl.DateTimeFormat('en-GB', {
    timeZone: ianaZone,
    year: 'numeric',
    month: 'numeric',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false
  });
  const map = {};
  for (const part of formatter.formatToParts(date)) {
    if (part.type !== 'literal') {
      map[part.type] = part.value;
    }
  }
  const rawHour = parseInt(map.hour, 10);
  return {
    year: parseInt(map.year, 10),
    monthIndex: parseInt(map.month, 10) - 1,
    day: parseInt(map.day, 10),
    hour: rawHour === 24 ? 0 : rawHour,
    minute: parseInt(map.minute, 10)
  };
}

/**
 * Formats HH:mm in the airport's local timezone (falling back to Asia/Baku when omitted).
 */
export function formatTimeInTimeZone(utcValue, timeZone) {
  const parts = getDatePartsInTimeZone(utcValue, timeZone);
  if (!parts) return '--:--';
  return `${String(parts.hour).padStart(2, '0')}:${String(parts.minute).padStart(2, '0')}`;
}

/**
 * Formats "D Month YYYY" in the airport's local timezone.
 */
export function formatDateInTimeZone(utcValue, timeZone, lang = 'az') {
  const parts = getDatePartsInTimeZone(utcValue, timeZone);
  if (!parts) return '---';
  const months = lang === 'en' ? MONTHS_EN : MONTHS_AZ;
  const monthName = months[parts.monthIndex] || '';
  return `${parts.day} ${monthName} ${parts.year}`;
}

/**
 * Formats "D Month YYYY, HH:mm" in the airport's local timezone.
 */
export function formatDateTimeInTimeZone(utcValue, timeZone, lang = 'az') {
  const parts = getDatePartsInTimeZone(utcValue, timeZone);
  if (!parts) return '---';
  const months = lang === 'en' ? MONTHS_EN : MONTHS_AZ;
  const monthName = months[parts.monthIndex] || '';
  const hh = String(parts.hour).padStart(2, '0');
  const mm = String(parts.minute).padStart(2, '0');
  return `${parts.day} ${monthName} ${parts.year}, ${hh}:${mm}`;
}

/**
 * Returns a concise human-readable timezone note ("yerli vaxt (UTC+0)" or fallback "Bakı vaxtı").
 */
export function getTimeZoneNote(timeZone, lang = 'az') {
  const label = resolveTimeZoneLabel(timeZone);
  if (label) {
    return lang === 'en' ? `local time (${label})` : `yerli vaxt (${label})`;
  }

  return lang === 'en' ? 'Baku time (UTC+4)' : 'Bakı vaxtı';
}

/**
 * Same note without its own parentheses, for text that is already wrapped in them:
 * "10:30 (local time, UTC+4)" instead of "10:30 (local time (UTC+4))".
 */
export function getTimeZoneNoteInline(timeZone, lang = 'az') {
  const label = resolveTimeZoneLabel(timeZone);
  if (label) {
    return lang === 'en' ? `local time, ${label}` : `yerli vaxt, ${label}`;
  }

  return lang === 'en' ? 'Baku time, UTC+4' : 'Bakı vaxtı';
}

/**
 * Display label of a zone: normalized fixed offset (e.g. "UTC+4") or a valid IANA name; null otherwise.
 */
function resolveTimeZoneLabel(timeZone) {
  const fixed = parseFixedOffset(timeZone);
  if (fixed) return fixed.normalizedLabel;

  const trimmed = typeof timeZone === 'string' ? timeZone.trim() : '';
  if (trimmed) {
    try {
      new Intl.DateTimeFormat('en-GB', { timeZone: trimmed });
      return trimmed;
    } catch {
      // Fall through
    }
  }

  return null;
}
