/**
 * SkyReserve - Spoken Date Parser (web-conventions)
 * Parses spoken natural language dates in Azerbaijani and English into ISO 'YYYY-MM-DD' format.
 * Pure Vanilla ES6+ - Zero external dependencies.
 */

const MONTHS_MAP = {
  // Azerbaijani
  yanvar: 0,
  yanvara: 0,
  fevral: 1,
  fevrala: 1,
  mart: 2,
  marta: 2,
  aprel: 3,
  aprelə: 3,
  may: 4,
  maya: 4,
  iyun: 5,
  iyuna: 5,
  iyul: 6,
  iyula: 6,
  avqust: 7,
  avqusta: 7,
  sentyabr: 8,
  sentyabra: 8,
  oktyabr: 9,
  oktyabra: 9,
  noyabr: 10,
  noyabra: 10,
  dekabr: 11,
  dekabra: 11,

  // English
  january: 0,
  february: 1,
  march: 2,
  april: 3,
  june: 5,
  july: 6,
  august: 7,
  september: 8,
  october: 9,
  november: 10,
  december: 11,
  jan: 0,
  feb: 1,
  mar: 2,
  apr: 3,
  jun: 5,
  jul: 6,
  aug: 7,
  sep: 8,
  oct: 9,
  nov: 10,
  dec: 11
};

const DAYS_OF_WEEK_MAP = {
  'bazar ertəsi': 1,
  monday: 1,
  'çərşənbə axşamı': 2,
  tuesday: 2,
  çərşənbə: 3,
  wednesday: 3,
  'cümə axşamı': 4,
  thursday: 4,
  cümə: 5,
  friday: 5,
  şənbə: 6,
  saturday: 6,
  bazar: 0,
  sunday: 0
};

/**
 * Formats a Date object into 'YYYY-MM-DD' suitable for HTML5 date inputs.
 * @param {Date} date
 * @returns {string}
 */
export function formatToDateInputString(date) {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, '0');
  const d = String(date.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

/**
 * Parses a spoken natural language phrase and extracts the intended departure date.
 * Recognizes relative phrases ("sabah", "bu gün", "birisi gün", "gələn həftə", "tomorrow")
 * and absolute date expressions ("15 dekabr", "25 noyabr 2026").
 * @param {string} text
 * @returns {string|null} ISO 'YYYY-MM-DD' or null if no date could be parsed.
 */
export function parseSpokenDate(text) {
  if (!text) return null;
  const lower = text.toLowerCase().trim();
  const now = new Date();

  // 1. Relative date keywords (Azerbaijani & English)
  if (lower.includes('birisi gün') || lower.includes('o biri gün') || lower.includes('biri gün') || lower.includes('day after tomorrow')) {
    const target = new Date(now);
    target.setDate(now.getDate() + 2);
    return formatToDateInputString(target);
  }

  if (lower.includes('sabah') || lower.includes('tomorrow')) {
    const target = new Date(now);
    target.setDate(now.getDate() + 1);
    return formatToDateInputString(target);
  }

  if (lower.includes('bu gün') || lower.includes('bugün') || lower.includes('today')) {
    return formatToDateInputString(now);
  }

  if (lower.includes('gələn həftə') || lower.includes('next week')) {
    const target = new Date(now);
    target.setDate(now.getDate() + 7);
    return formatToDateInputString(target);
  }

  // 2. Day of week expressions (e.g. "gələn cümə", "friday")
  for (const [dayName, dayIndex] of Object.entries(DAYS_OF_WEEK_MAP)) {
    if (lower.includes(dayName)) {
      const target = new Date(now);
      const currentDay = now.getDay();
      let diff = dayIndex - currentDay;
      if (diff <= 0) diff += 7; // Next occurrence
      target.setDate(now.getDate() + diff);
      return formatToDateInputString(target);
    }
  }

  // 3. Absolute dates (e.g. "15 dekabr", "15th of December", "25 noyabr 2026")
  // Match patterns like "15 dekabr", "15-i dekabr", "dekabrın 15-i", "december 15"
  const regexPatterns = [
    // Pattern: 15 dekabr, 15 dekabra, 15-i dekabr
    /(\b\d{1,2})(?:-i|-si|-sı|-cı|-ci|-cu|-cü)?\s+([a-zçəöğşı]+)(?:\s+(\d{4}))?/i,
    // Pattern: dekabrın 15-i, dekabr 15
    /([a-zçəöğşı]+)(?:ın|in|un|ün)?\s+(\b\d{1,2})(?:-i|-si|-sı)?(?:\s+(\d{4}))?/i
  ];

  for (const regex of regexPatterns) {
    const match = lower.match(regex);
    if (match) {
      let day;
      let monthName;
      let year = match[3] ? parseInt(match[3], 10) : now.getFullYear();

      if (!isNaN(parseInt(match[1], 10))) {
        day = parseInt(match[1], 10);
        monthName = match[2];
      } else {
        monthName = match[1];
        day = parseInt(match[2], 10);
      }

      const cleanMonth = monthName.replace(/(ın|in|un|ün|da|də|a|ə)$/, '');
      if (cleanMonth in MONTHS_MAP) {
        const monthIdx = MONTHS_MAP[cleanMonth];
        const target = new Date(year, monthIdx, day);

        // If target date in current year is already past, roll forward to next year
        if (target < now && !match[3]) {
          target.setFullYear(now.getFullYear() + 1);
        }

        return formatToDateInputString(target);
      }
    }
  }

  return null;
}
