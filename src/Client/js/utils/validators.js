/**
 * SkyReserve - Client Validation Utilities
 * Enforces field validations matching ASP.NET Core FluentValidation rules.
 * Supports Unicode personal names (including Azerbaijani Latin characters: Ə, Ğ, Ş, etc.).
 * Messages come from i18n, so they follow the current language.
 */

import { i18n } from './i18n.js';

// Matches Unicode letters, spaces, hyphens, and apostrophes (equivalent to \p{L})
const UNICODE_NAME_REGEX = /^[\p{L}\s\-']+$/u;

// Passport / National ID: 6 to 12 alphanumeric characters
const PASSPORT_REGEX = /^[a-zA-Z0-9]{6,12}$/;

// Phone number: optional + followed by 7 to 20 digits, spaces, hyphens, parens
const PHONE_REGEX = /^\+?[0-9\s\-()]{7,20}$/;

// Card expiry MM/YY
const EXPIRY_REGEX = /^(0[1-9]|1[0-2])\/([0-9]{2})$/;

// Practical RFC 5322 email regex. Same domain rule as the backend contact validator:
// labels must not start or end with "-", and the last label (TLD) has at least 2 characters.
const EMAIL_REGEX = /^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*\.[a-zA-Z0-9][a-zA-Z0-9-]{0,61}[a-zA-Z0-9]$/;

/**
 * Normalizes a passport / national ID number by trimming, removing spaces/hyphens, and uppercasing.
 * @param {string} passport
 * @returns {string}
 */
export function normalizePassport(passport) {
  if (!passport) return '';
  return String(passport).trim().replace(/[\s-]+/g, '').toUpperCase();
}

/**
 * Validates passport / national ID number (6 to 12 alphanumeric characters after normalization).
 * @param {string} passport
 * @returns {{ isValid: boolean, error: string | null }}
 */
export function validatePassport(passport) {
  const normalized = normalizePassport(passport);
  if (!normalized) {
    return { isValid: false, error: i18n.t('validation.passportRequired') };
  }

  if (!PASSPORT_REGEX.test(normalized)) {
    return { isValid: false, error: i18n.t('validation.passportFormat') };
  }

  return { isValid: true, error: null };
}

/**
 * Validates passenger date of birth (must not be in the future, and not older than 120 years).
 * @param {string} dobStr - YYYY-MM-DD
 * @returns {{ isValid: boolean, error: string | null }}
 */
export function validateDateOfBirth(dobStr) {
  if (!dobStr || !dobStr.trim()) {
    return { isValid: false, error: i18n.t('validation.dobRequired') };
  }

  const dob = new Date(dobStr + 'T00:00:00');
  if (isNaN(dob.getTime())) {
    return { isValid: false, error: i18n.t('validation.dobInvalid') };
  }

  const now = new Date();
  const today = new Date(now.getFullYear(), now.getMonth(), now.getDate());

  if (dob > today) {
    return { isValid: false, error: i18n.t('validation.dobFuture') };
  }

  const minDate = new Date(today.getFullYear() - 120, today.getMonth(), today.getDate());
  if (dob < minDate) {
    return { isValid: false, error: i18n.t('validation.dobTooOld') };
  }

  return { isValid: true, error: null };
}

/**
 * Validates contact or passenger phone number.
 * @param {string} phone
 * @returns {{ isValid: boolean, error: string | null }}
 */
export function validatePhone(phone) {
  if (!phone || !phone.trim()) {
    return { isValid: false, error: i18n.t('validation.phoneRequired') };
  }

  const trimmed = phone.trim();
  if (trimmed.length > 20 || !PHONE_REGEX.test(trimmed)) {
    return { isValid: false, error: i18n.t('validation.phoneFormat') };
  }

  return { isValid: true, error: null };
}

/**
 * Validates credit card number with Luhn algorithm checksum.
 * @param {string} cardNumber
 * @returns {{ isValid: boolean, error: string | null }}
 */
export function validateCardNumber(cardNumber) {
  if (!cardNumber || !cardNumber.trim()) {
    return { isValid: false, error: i18n.t('validation.cardRequired') };
  }

  const digits = cardNumber.replace(/\D/g, '');
  if (digits.length < 13 || digits.length > 19) {
    return { isValid: false, error: i18n.t('validation.cardLength') };
  }

  // Luhn Algorithm Checksum
  let sum = 0;
  let shouldDouble = false;
  for (let i = digits.length - 1; i >= 0; i--) {
    let digit = parseInt(digits.charAt(i), 10);
    if (shouldDouble) {
      digit *= 2;
      if (digit > 9) digit -= 9;
    }
    sum += digit;
    shouldDouble = !shouldDouble;
  }

  if (sum % 10 !== 0) {
    return { isValid: false, error: i18n.t('validation.cardLuhn') };
  }

  return { isValid: true, error: null };
}

/**
 * Validates card expiration in MM/YY format. Must not be expired.
 * @param {string} expiryStr - MM/YY
 * @returns {{ isValid: boolean, error: string | null, month?: number, year?: number }}
 */
export function validateCardExpiry(expiryStr) {
  if (!expiryStr || !expiryStr.trim()) {
    return { isValid: false, error: i18n.t('validation.expiryRequired') };
  }

  const trimmed = expiryStr.trim();
  const match = EXPIRY_REGEX.exec(trimmed);
  if (!match) {
    return { isValid: false, error: i18n.t('validation.expiryFormat') };
  }

  const month = parseInt(match[1], 10);
  const yearTwoDigits = parseInt(match[2], 10);
  const fullYear = 2000 + yearTwoDigits;

  const now = new Date();
  const currentYear = now.getFullYear();
  const currentMonth = now.getMonth() + 1; // 1-12

  if (fullYear < currentYear || (fullYear === currentYear && month < currentMonth)) {
    return { isValid: false, error: i18n.t('validation.expiryPast') };
  }

  return { isValid: true, error: null, month, year: fullYear };
}

/**
 * Validates Card CVV code (3 or 4 digits).
 * @param {string} cvv
 * @returns {{ isValid: boolean, error: string | null }}
 */
export function validateCvv(cvv) {
  if (!cvv || !cvv.trim()) {
    return { isValid: false, error: i18n.t('validation.cvvRequired') };
  }

  const trimmed = cvv.trim();
  if (!/^[0-9]{3,4}$/.test(trimmed)) {
    return { isValid: false, error: i18n.t('validation.cvvFormat') };
  }

  return { isValid: true, error: null };
}

/**
 * Validates email format and length.
 * @param {string} email
 * @returns {{ isValid: boolean, error: string | null }}
 */
export function validateEmail(email) {
  if (!email || !email.trim()) {
    return { isValid: false, error: i18n.t('validation.emailRequired') };
  }

  const trimmed = email.trim();
  if (trimmed.length > 256) {
    return { isValid: false, error: i18n.t('validation.emailTooLong') };
  }

  if (!EMAIL_REGEX.test(trimmed)) {
    return { isValid: false, error: i18n.t('validation.emailFormat') };
  }

  return { isValid: true, error: null };
}

/**
 * Validates password complexity against ASP.NET Identity rules:
 * - At least 8 characters
 * - At least one uppercase letter (A-Z)
 * - At least one lowercase letter (a-z)
 * - At least one digit (0-9)
 * - At least one non-alphanumeric special character
 * @param {string} password
 * @returns {{ isValid: boolean, errors: string[], error: string | null }}
 */
export function validatePassword(password) {
  if (!password) {
    return {
      isValid: false,
      errors: [i18n.t('validation.passwordRequired')],
      error: i18n.t('validation.passwordRequired')
    };
  }

  const errors = [];
  if (password.length < 8) {
    errors.push(i18n.t('validation.passwordLength'));
  }
  if (!/[A-Z]/.test(password)) {
    errors.push(i18n.t('validation.passwordUpper'));
  }
  if (!/[a-z]/.test(password)) {
    errors.push(i18n.t('validation.passwordLower'));
  }
  if (!/[0-9]/.test(password)) {
    errors.push(i18n.t('validation.passwordNumber'));
  }
  if (!/[^a-zA-Z0-9]/.test(password)) {
    errors.push(i18n.t('validation.passwordSpecial'));
  }

  return {
    isValid: errors.length === 0,
    errors,
    error: errors.length > 0 ? errors[0] : null
  };
}

/**
 * Validates Unicode personal names (First Name, Last Name).
 * Fully supports Azerbaijani letters: Ə, ə, I, ı, İ, i, Ö, ö, Ğ, ğ, Ç, ç, Ş, ş, Ü, ü.
 * @param {string} name
 * @param {string} fieldLabel
 * @returns {{ isValid: boolean, error: string | null }}
 */
export function validateName(name, fieldLabel = i18n.t('validation.labelName')) {
  if (!name || !name.trim()) {
    return { isValid: false, error: i18n.tf('validation.nameRequired', { field: fieldLabel }) };
  }

  const trimmed = name.trim();
  if (trimmed.length > 50) {
    return { isValid: false, error: i18n.tf('validation.nameTooLong', { field: fieldLabel }) };
  }

  if (!UNICODE_NAME_REGEX.test(trimmed)) {
    return { isValid: false, error: i18n.tf('validation.nameChars', { field: fieldLabel }) };
  }

  return { isValid: true, error: null };
}

/**
 * Validates password confirmation match.
 * @param {string} password
 * @param {string} confirmPassword
 * @returns {{ isValid: boolean, error: string | null }}
 */
export function validateConfirmPassword(password, confirmPassword) {
  if (!confirmPassword) {
    return { isValid: false, error: i18n.t('validation.confirmRequired') };
  }

  if (password !== confirmPassword) {
    return { isValid: false, error: i18n.t('validation.confirmMismatch') };
  }

  return { isValid: true, error: null };
}
