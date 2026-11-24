/**
 * SkyReserve - Spoken Number Parser (web-conventions)
 * Parses spoken numbers and passenger counts in Azerbaijani and English.
 * Pure Vanilla ES6+ - Zero external dependencies.
 */

const WORDS_TO_NUMBER = {
  // Azerbaijani
  tək: 1,
  bir: 1,
  iki: 2,
  cüt: 2,
  üç: 3,
  uc: 3,
  dörd: 4,
  dord: 4,
  beş: 5,
  bes: 5,
  altı: 6,
  alti: 6,
  yeddi: 7,
  səkkiz: 8,
  sekkiz: 8,
  doqquz: 9,

  // English
  single: 1,
  one: 1,
  two: 2,
  double: 2,
  pair: 2,
  three: 3,
  four: 4,
  five: 5,
  six: 6,
  seven: 7,
  eight: 8,
  nine: 9
};

/**
 * Parses spoken passenger count from natural speech text.
 * Recognizes phrases like:
 * - "iki nəfər" -> 2
 * - "3 sərnişin" -> 3
 * - "bir bilet" -> 1
 * - "two passengers" -> 2
 * - "1 person" -> 1
 * - "dörd" -> 4
 * @param {string} text
 * @returns {number|null} Integer between 1 and 9, or null if no passenger count found.
 */
export function parsePassengerCount(text) {
  if (!text) return null;
  const lower = text.toLowerCase().trim();

  // Pattern A: Number word + passenger keyword (e.g. "iki nəfər", "three passengers", "2 sərnişin")
  const keywordPattern = /\b(\d+|bir|iki|üç|uc|dörd|dord|beş|bes|altı|alti|yeddi|səkkiz|sekkiz|doqquz|one|two|three|four|five|six|seven|eight|nine)\s*(nəfər|nefer|sərnişin|sernisin|bilet|adam|person|passenger|passengers|tickets?|people)?\b/i;
  const match = lower.match(keywordPattern);

  if (match) {
    const rawVal = match[1];
    let num = null;

    if (!isNaN(parseInt(rawVal, 10))) {
      num = parseInt(rawVal, 10);
    } else if (rawVal in WORDS_TO_NUMBER) {
      num = WORDS_TO_NUMBER[rawVal];
    }

    if (num && num >= 1 && num <= 9) {
      return num;
    }
  }

  // Pattern B: Standalone word matching in text (e.g. user just said "iki" or "two")
  const tokens = lower.split(/\s+/);
  for (const token of tokens) {
    if (token in WORDS_TO_NUMBER) {
      return WORDS_TO_NUMBER[token];
    }
    const parsed = parseInt(token, 10);
    if (!isNaN(parsed) && parsed >= 1 && parsed <= 9) {
      return parsed;
    }
  }

  return null;
}
