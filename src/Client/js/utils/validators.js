/**
 * SkyReserve - Client Validation Utilities
 * Enforces field validations matching ASP.NET Core FluentValidation rules.
 * Supports Unicode personal names (including Azerbaijani Latin characters: Ə, Ğ, Ş, etc.).
 */

// Matches Unicode letters, spaces, hyphens, and apostrophes (equivalent to \p{L})
const UNICODE_NAME_REGEX = /^[\p{L}\s\-']+$/u;

// Passport / National ID: 6 to 12 alphanumeric characters
const PASSPORT_REGEX = /^[a-zA-Z0-9]{6,12}$/;

// Phone number: optional + followed by 7 to 20 digits, spaces, hyphens, parens
const PHONE_REGEX = /^\+?[0-9\s\-()]{7,20}$/;

// Card expiry MM/YY
const EXPIRY_REGEX = /^(0[1-9]|1[0-2])\/([0-9]{2})$/;

// RFC 5322 compliant practical email regex
const EMAIL_REGEX = /^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)+$/;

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
    return { isValid: false, error: 'Şəxsiyyət vəsiqəsi / Pasport nömrəsi mütləqdir.' };
  }

  if (!PASSPORT_REGEX.test(normalized)) {
    return { isValid: false, error: 'Pasport / Vəsiqə nömrəsi 6-12 hərf və ya rəqəmdən ibarət olmalıdır (məs: AZE12345678).' };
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
    return { isValid: false, error: 'Doğum tarixi mütləqdir.' };
  }

  const dob = new Date(dobStr + 'T00:00:00');
  if (isNaN(dob.getTime())) {
    return { isValid: false, error: 'Düzgün doğum tarixi daxil edin.' };
  }

  const now = new Date();
  const today = new Date(now.getFullYear(), now.getMonth(), now.getDate());

  if (dob > today) {
    return { isValid: false, error: 'Doğum tarixi gələcəkdə ola bilməz.' };
  }

  const minDate = new Date(today.getFullYear() - 120, today.getMonth(), today.getDate());
  if (dob < minDate) {
    return { isValid: false, error: 'Sərnişin 120 yaşdan böyük ola bilməz.' };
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
    return { isValid: false, error: 'Əlaqə nömrəsi mütləqdir.' };
  }

  const trimmed = phone.trim();
  if (trimmed.length > 20 || !PHONE_REGEX.test(trimmed)) {
    return { isValid: false, error: 'Düzgün telefon nömrəsi daxil edin (məsələn: +994501234567).' };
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
    return { isValid: false, error: 'Kart nömrəsi mütləqdir.' };
  }

  const digits = cardNumber.replace(/\D/g, '');
  if (digits.length < 13 || digits.length > 19) {
    return { isValid: false, error: 'Kart nömrəsi 13-19 rəqəmdən ibarət olmalıdır.' };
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
    return { isValid: false, error: 'Kart nömrəsi etibarsızdır (Luhn yoxlanışı uğursuz oldu).' };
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
    return { isValid: false, error: 'Bitmə tarixi mütləqdir (MM/YY).' };
  }

  const trimmed = expiryStr.trim();
  const match = EXPIRY_REGEX.exec(trimmed);
  if (!match) {
    return { isValid: false, error: 'Bitmə tarixi MM/YY formatında olmalıdır (məs: 12/28).' };
  }

  const month = parseInt(match[1], 10);
  const yearTwoDigits = parseInt(match[2], 10);
  const fullYear = 2000 + yearTwoDigits;

  const now = new Date();
  const currentYear = now.getFullYear();
  const currentMonth = now.getMonth() + 1; // 1-12

  if (fullYear < currentYear || (fullYear === currentYear && month < currentMonth)) {
    return { isValid: false, error: 'Kartın istifadə müddəti bitib.' };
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
    return { isValid: false, error: 'CVV kodu mütləqdir.' };
  }

  const trimmed = cvv.trim();
  if (!/^[0-9]{3,4}$/.test(trimmed)) {
    return { isValid: false, error: 'CVV 3 və ya 4 rəqəmli olmalıdır.' };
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
    return { isValid: false, error: 'E-poçt ünvanı mütləqdir.' };
  }

  const trimmed = email.trim();
  if (trimmed.length > 256) {
    return { isValid: false, error: 'E-poçt ünvanı 256 simvoldan çox ola bilməz.' };
  }

  if (!EMAIL_REGEX.test(trimmed)) {
    return { isValid: false, error: 'Düzgün e-poçt ünvanı daxil edin (məsələn: ad@domain.com).' };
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
      errors: ['Şifrə mütləqdir.'],
      error: 'Şifrə mütləqdir.'
    };
  }

  const errors = [];
  if (password.length < 8) {
    errors.push('Şifrə ən azı 8 simvoldan ibarət olmalıdır.');
  }
  if (!/[A-Z]/.test(password)) {
    errors.push('Ən azı 1 böyük hərf olmalıdır (A-Z).');
  }
  if (!/[a-z]/.test(password)) {
    errors.push('Ən azı 1 kiçik hərf olmalıdır (a-z).');
  }
  if (!/[0-9]/.test(password)) {
    errors.push('Ən azı 1 rəqəm olmalıdır (0-9).');
  }
  if (!/[^a-zA-Z0-9]/.test(password)) {
    errors.push('Ən azı 1 xüsusi simvol olmalıdır (!@#$%^&* və s.).');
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
export function validateName(name, fieldLabel = 'Ad') {
  if (!name || !name.trim()) {
    return { isValid: false, error: `${fieldLabel} mütləqdir.` };
  }

  const trimmed = name.trim();
  if (trimmed.length > 50) {
    return { isValid: false, error: `${fieldLabel} 50 simvoldan çox ola bilməz.` };
  }

  if (!UNICODE_NAME_REGEX.test(trimmed)) {
    return { isValid: false, error: `${fieldLabel} yalnız hərflər, boşluq, defis və ya apostrofdan ibarət ola bilər.` };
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
    return { isValid: false, error: 'Şifrənin təkrarı mütləqdir.' };
  }

  if (password !== confirmPassword) {
    return { isValid: false, error: 'Şifrələr uyğun gəlmir.' };
  }

  return { isValid: true, error: null };
}
