/**
 * Single source of truth for baggage and meal option display labels and checkout pricing.
 */

import { i18n } from './i18n.js';

export const BAGGAGE_OPTIONS = Object.freeze([
  { code: 'Standard', price: 0, labelKey: 'ticket.baggageStandard' },
  { code: 'Heavy20', price: 25, labelKey: 'ticket.baggageHeavy20' },
  { code: 'Heavy32', price: 45, labelKey: 'ticket.baggageHeavy32' }
]);

export const MEAL_OPTIONS = Object.freeze([
  { code: 'Standard', price: 0, labelKey: 'ticket.mealStandard' },
  { code: 'Breakfast', price: 15, labelKey: 'ticket.mealBreakfast' },
  { code: 'Vegetarian', price: 18, labelKey: 'ticket.mealVegetarian' },
  { code: 'Halal', price: 15, labelKey: 'ticket.mealHalal' }
]);

const BAGGAGE_MAP = new Map(BAGGAGE_OPTIONS.map((o) => [o.code.toUpperCase(), o]));
const MEAL_MAP = new Map(MEAL_OPTIONS.map((o) => [o.code.toUpperCase(), o]));

/**
 * Returns the canonical display label for a stored baggage option code.
 * @param {string|null|undefined} code
 * @returns {string}
 */
export function getBaggageLabel(code) {
  const trimmed = typeof code === 'string' ? code.trim() : '';
  if (!trimmed) return i18n.t(BAGGAGE_OPTIONS[0].labelKey);
  const entry = BAGGAGE_MAP.get(trimmed.toUpperCase());
  return entry ? i18n.t(entry.labelKey) : trimmed;
}

/**
 * Returns the canonical display label for a stored meal option code.
 * @param {string|null|undefined} code
 * @returns {string}
 */
export function getMealLabel(code) {
  const trimmed = typeof code === 'string' ? code.trim() : '';
  if (!trimmed) return i18n.t(MEAL_OPTIONS[0].labelKey);
  const entry = MEAL_MAP.get(trimmed.toUpperCase());
  return entry ? i18n.t(entry.labelKey) : trimmed;
}

/**
 * Builds `<option>` markup for the checkout baggage selector.
 */
export function renderBaggageSelectOptions() {
  return BAGGAGE_OPTIONS
    .map((o) => {
      const priceSuffix = o.price > 0 ? `+${o.price} ₼` : '0 ₼';
      return `<option value="${o.code}" data-price="${o.price}">${i18n.t(o.labelKey)} — ${priceSuffix}</option>`;
    })
    .join('\n              ');
}

/**
 * Builds `<option>` markup for the checkout meal selector.
 */
export function renderMealSelectOptions() {
  return MEAL_OPTIONS
    .map((o) => {
      const priceSuffix = o.price > 0 ? `+${o.price} ₼` : '0 ₼';
      return `<option value="${o.code}" data-price="${o.price}">${i18n.t(o.labelKey)} — ${priceSuffix}</option>`;
    })
    .join('\n              ');
}
