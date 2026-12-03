/**
 * SkyReserve - City & Airport Matcher (web-conventions)
 * Handles Azerbaijani grammatical case suffix stripping, transliteration normalization,
 * Levenshtein fuzzy matching, and origin/destination route extraction.
 * Pure Vanilla ES6+ - Zero external dependencies.
 */

// Common fallback airports for offline / immediate matching
export const DEFAULT_AIRPORTS = [
  { id: 1, iataCode: 'GYD', name: 'Heydar Aliyev International Airport', city: 'Baku', country: 'Azerbaijan', aliases: 'Baku,Bakı,Baki,Баку' },
  { id: 2, iataCode: 'IST', name: 'Istanbul Airport', city: 'Istanbul', country: 'Turkey', aliases: 'Istanbul,İstanbul,Istanbul Airport,Стамбул' },
  { id: 3, iataCode: 'SAW', name: 'Sabiha Gokcen International Airport', city: 'Istanbul', country: 'Turkey', aliases: 'Istanbul,İstanbul,Sabiha Gökçen,Sabiha Gokcen' },
  { id: 4, iataCode: 'DXB', name: 'Dubai International Airport', city: 'Dubai', country: 'United Arab Emirates', aliases: 'Dubai,Dubay,Дубай' },
  { id: 7, iataCode: 'FRA', name: 'Frankfurt Airport', city: 'Frankfurt', country: 'Germany', aliases: 'Frankfurt,Франкфурт' },
  { id: 6, iataCode: 'LHR', name: 'Heathrow Airport', city: 'London', country: 'United Kingdom', aliases: 'London,Londan,Лондон' },
  { id: 5, iataCode: 'JFK', name: 'John F. Kennedy International Airport', city: 'New York', country: 'United States', aliases: 'New York,Nyu-York,Нью-Йорк' }
];

/**
 * Azerbaijani grammatical case suffixes for ablative (from) and dative/locative (to).
 */
const ORIGIN_SUFFIXES = ['dan', 'dən', 'tan', 'tən'];
const DESTINATION_SUFFIXES = ['ya', 'yə', 'a', 'ə'];
const OTHER_SUFFIXES = ['da', 'də', 'nı', 'ni', 'nu', 'nü', 'ın', 'in', 'un', 'ün'];

/**
 * Normalizes text for insensitive comparison (collapses accents, lowercase).
 * @param {string} str
 * @returns {string}
 */
export function normalizeAzerbaijani(str) {
  if (!str) return '';
  return str
    .toLowerCase()
    .replace(/ə/g, 'e')
    .replace(/ı/g, 'i')
    .replace(/ö/g, 'o')
    .replace(/ü/g, 'u')
    .replace(/ğ/g, 'g')
    .replace(/ş/g, 's')
    .replace(/ç/g, 'c')
    .trim();
}

/**
 * Calculates Levenshtein distance between two strings.
 * @param {string} a
 * @param {string} b
 * @returns {number}
 */
export function levenshteinDistance(a, b) {
  const s1 = normalizeAzerbaijani(a);
  const s2 = normalizeAzerbaijani(b);

  if (s1 === s2) return 0;
  if (!s1.length) return s2.length;
  if (!s2.length) return s1.length;

  const matrix = [];
  for (let i = 0; i <= s2.length; i++) matrix[i] = [i];
  for (let j = 0; j <= s1.length; j++) matrix[0][j] = j;

  for (let i = 1; i <= s2.length; i++) {
    for (let j = 1; j <= s1.length; j++) {
      if (s2[i - 1] === s1[j - 1]) {
        matrix[i][j] = matrix[i - 1][j - 1];
      } else {
        matrix[i][j] = Math.min(
          matrix[i - 1][j - 1] + 1, // substitution
          matrix[i][j - 1] + 1,     // insertion
          matrix[i - 1][j] + 1      // deletion
        );
      }
    }
  }

  return matrix[s2.length][s1.length];
}

/**
 * Strips Azerbaijani grammatical case suffixes from a city word.
 * Returns { base, role: 'origin'|'destination'|null }
 * @param {string} rawWord
 * @returns {{ base: string, role: string|null }}
 */
export function stripCaseSuffixes(rawWord) {
  if (!rawWord) return { base: '', role: null };
  const word = rawWord.toLowerCase().trim();

  // 1. Check Origin suffixes (-dan, -dən, -tan, -tən)
  for (const suf of ORIGIN_SUFFIXES) {
    if (word.endsWith(suf) && word.length > suf.length + 2) {
      return { base: word.slice(0, -suf.length), role: 'origin' };
    }
  }

  // 2. Check Destination suffixes (-ya, -yə, -a, -ə)
  for (const suf of DESTINATION_SUFFIXES) {
    if (word.endsWith(suf) && word.length > suf.length + 2) {
      return { base: word.slice(0, -suf.length), role: 'destination' };
    }
  }

  // 3. Other suffixes (-da, -də, etc.)
  for (const suf of OTHER_SUFFIXES) {
    if (word.endsWith(suf) && word.length > suf.length + 2) {
      return { base: word.slice(0, -suf.length), role: null };
    }
  }

  return { base: word, role: null };
}

/**
 * Matches a word against the airports list using exact, alias, and fuzzy matching.
 * @param {string} query
 * @param {Array} [airports]
 * @returns {object|null} Matched airport or null
 */
export function matchAirport(query, airports = DEFAULT_AIRPORTS) {
  if (!query) return null;
  const list = airports && airports.length ? airports : DEFAULT_AIRPORTS;

  const cleanQuery = query.toLowerCase().trim();
  const normQuery = normalizeAzerbaijani(cleanQuery);
  const { base: strippedBase } = stripCaseSuffixes(cleanQuery);
  const normStripped = normalizeAzerbaijani(strippedBase);

  // 1. Exact matches on IATA code, city, name, or aliases
  for (const apt of list) {
    if (apt.iataCode && apt.iataCode.toLowerCase() === cleanQuery) return apt;

    const aliases = (apt.aliases ? apt.aliases.split(',') : [])
      .concat([apt.city, apt.name, apt.iataCode])
      .map((a) => a.trim().toLowerCase());

    for (const alias of aliases) {
      if (alias === cleanQuery || alias === strippedBase) return apt;
      if (normalizeAzerbaijani(alias) === normQuery || normalizeAzerbaijani(alias) === normStripped) {
        return apt;
      }
    }
  }

  // 2. Fuzzy Levenshtein match (distance <= 2)
  let bestMatch = null;
  let minDistance = 3;

  for (const apt of list) {
    const candidates = [apt.city, apt.iataCode]
      .concat(apt.aliases ? apt.aliases.split(',') : [])
      .map((c) => c.trim().toLowerCase());

    for (const cand of candidates) {
      const d1 = levenshteinDistance(strippedBase, cand);
      const d2 = levenshteinDistance(cleanQuery, cand);
      const dist = Math.min(d1, d2);

      if (dist < minDistance) {
        minDistance = dist;
        bestMatch = apt;
      }
    }
  }

  return bestMatch;
}

/**
 * Extracts origin and destination airports from a spoken natural language phrase.
 * Supports patterns:
 * - "Bakıdan İstanbula" (Azerbaijani case suffixes)
 * - "From Baku to Istanbul" (English prepositions)
 * - "Baku Istanbul" (Sequential city tokens)
 * @param {string} phrase
 * @param {Array} [airports]
 * @returns {{ origin: object|null, destination: object|null }}
 */
export function extractRouteFromPhrase(phrase, airports = DEFAULT_AIRPORTS) {
  if (!phrase) return { origin: null, destination: null };

  const tokens = phrase
    .toLowerCase()
    .replace(/[.,!?;:]/g, ' ')
    .split(/\s+/)
    .filter(Boolean);

  let origin = null;
  let destination = null;

  // Pattern A: English prepositions "from [city] to [city]"
  for (let i = 0; i < tokens.length; i++) {
    if (tokens[i] === 'from' && tokens[i + 1]) {
      const apt = matchAirport(tokens[i + 1], airports);
      if (apt) origin = apt;
    }
    if (tokens[i] === 'to' && tokens[i + 1]) {
      const apt = matchAirport(tokens[i + 1], airports);
      if (apt) destination = apt;
    }
  }

  if (origin && destination) {
    return { origin, destination };
  }

  // Pattern B: Azerbaijani case suffixes (-dan/-dən -> origin, -a/-ə/-ya/-yə -> destination)
  for (const token of tokens) {
    const { base, role } = stripCaseSuffixes(token);
    const matched = matchAirport(base, airports);

    if (matched) {
      if (role === 'origin' && !origin) {
        origin = matched;
      } else if (role === 'destination' && !destination) {
        destination = matched;
      }
    }
  }

  if (origin && destination) {
    return { origin, destination };
  }

  // Pattern C: Sequential airport matches if roles couldn't be strictly identified
  const matchedTokens = [];
  for (const token of tokens) {
    const { base } = stripCaseSuffixes(token);
    const matched = matchAirport(base, airports);
    if (matched && !matchedTokens.some((m) => m.id === matched.id)) {
      matchedTokens.push(matched);
    }
  }

  // Fill only the missing role, and never with the city already used for the other role:
  // "İstanbula" alone must give { origin: null, destination: IST }, not IST -> IST
  const isTaken = (m, taken) => Boolean(taken)
    && (m.id === taken.id || (Boolean(m.city) && m.city.toLowerCase() === (taken.city || '').toLowerCase()));
  const unused = matchedTokens.filter((m) => !isTaken(m, origin) && !isTaken(m, destination));
  if (!origin && unused.length > 0) {
    origin = unused.shift();
  }
  if (!destination && unused.length > 0) {
    destination = unused.shift();
  }

  return { origin, destination };
}
