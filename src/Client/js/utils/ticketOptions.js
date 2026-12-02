/**
 * Single source of truth for baggage and meal option display labels and checkout pricing.
 */

export const BAGGAGE_OPTIONS = Object.freeze([
  { code: 'Standard', price: 0, label: 'Standart (20 kq)' },
  { code: 'Heavy20', price: 25, label: 'Əlavə +20 kq' },
  { code: 'Heavy32', price: 45, label: 'Əlavə +32 kq' }
]);

export const MEAL_OPTIONS = Object.freeze([
  { code: 'Standard', price: 0, label: 'Standart qəlyanaltı' },
  { code: 'Breakfast', price: 15, label: 'İsti səhər yeməyi' },
  { code: 'Vegetarian', price: 18, label: 'Vegetarian menyusu' },
  { code: 'Halal', price: 15, label: 'Halal xüsusi menyu' }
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
  if (!trimmed) return BAGGAGE_OPTIONS[0].label;
  const entry = BAGGAGE_MAP.get(trimmed.toUpperCase());
  return entry ? entry.label : trimmed;
}

/**
 * Returns the canonical display label for a stored meal option code.
 * @param {string|null|undefined} code
 * @returns {string}
 */
export function getMealLabel(code) {
  const trimmed = typeof code === 'string' ? code.trim() : '';
  if (!trimmed) return MEAL_OPTIONS[0].label;
  const entry = MEAL_MAP.get(trimmed.toUpperCase());
  return entry ? entry.label : trimmed;
}

/**
 * Builds `<option>` markup for the checkout baggage selector.
 */
export function renderBaggageSelectOptions() {
  return BAGGAGE_OPTIONS
    .map((o) => {
      const priceSuffix = o.price > 0 ? `+${o.price} ₼` : '0 ₼';
      return `<option value="${o.code}" data-price="${o.price}">${o.label} — ${priceSuffix}</option>`;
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
      return `<option value="${o.code}" data-price="${o.price}">${o.label} — ${priceSuffix}</option>`;
    })
    .join('\n              ');
}
