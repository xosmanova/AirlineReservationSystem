/**
 * SkyReserve - Voice Search Query Parser
 * Combines route extraction, date parsing, and passenger count parsing into a single unified result.
 * Conforms to web-conventions and PLAN.md Day 25 completion criterion.
 * Pure Vanilla ES6+ - Zero external dependencies.
 */

import { extractRouteFromPhrase, matchAirport, DEFAULT_AIRPORTS } from './cityMatcher.js';
import { parseSpokenDate } from './dateParser.js';
import { parsePassengerCount } from './numberParser.js';

/**
 * Parses a full voice command (e.g. "Bakıdan İstanbula sabah iki nəfər") into form-ready values.
 * @param {string} query
 * @param {Array} [airports]
 * @returns {{
 *   origin: object|null,
 *   destination: object|null,
 *   date: string|null,
 *   passengers: number|null,
 *   rawQuery: string
 * }}
 */
export function parseVoiceSearchQuery(query, airports = DEFAULT_AIRPORTS) {
  if (!query || typeof query !== 'string') {
    return {
      origin: null,
      destination: null,
      date: null,
      passengers: null,
      rawQuery: ''
    };
  }

  const cleanQuery = query.trim();

  // 1. Extract Route (Origin and Destination)
  const { origin, destination } = extractRouteFromPhrase(cleanQuery, airports);

  // 2. Extract Departure Date
  const date = parseSpokenDate(cleanQuery);

  // 3. Extract Passenger Count
  const passengers = parsePassengerCount(cleanQuery);

  return {
    origin,
    destination,
    date,
    passengers: passengers || 1, // Default 1 passenger if not specified
    rawQuery: cleanQuery
  };
}

export {
  extractRouteFromPhrase,
  matchAirport,
  parseSpokenDate,
  parsePassengerCount
};
