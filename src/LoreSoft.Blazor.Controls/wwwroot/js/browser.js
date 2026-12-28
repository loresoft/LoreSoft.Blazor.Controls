/**
 * Browser Module
 * Reads the culture settings of the browser
 */

/**
 * Gets the time zone of the browser
 * @returns {string|null} The IANA time zone name, or null when it is not available
 */
export function browserTimeZone() {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone;
  } catch (error) {
    console.error('Error getting timezone:', error);
    return null;
  }
}

/**
 * Gets the preferred language of the browser
 * @returns {string} The language tag, for example en-US
 */
export function browserLanguage() {
  return navigator.language;
}
