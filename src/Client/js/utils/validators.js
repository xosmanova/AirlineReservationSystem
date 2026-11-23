/**
 * SkyReserve - Client Validation Utilities
 * Enforces field validations matching ASP.NET Core FluentValidation rules.
 * Supports Unicode personal names (including Azerbaijani Latin characters: Ə, Ğ, Ş, etc.).
 */

// Matches Unicode letters, spaces, hyphens, and apostrophes (equivalent to \p{L})
const UNICODE_NAME_REGEX = /^[\p{L}\s\-']+$/u;

// RFC 5322 compliant practical email regex
const EMAIL_REGEX = /^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)+$/;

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
