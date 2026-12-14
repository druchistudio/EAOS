/** Owner-approved password policy. The server remains authoritative. */
export const PASSWORD_RULE = "Use at least 6 characters with an uppercase letter, a lowercase letter, a number, and a special character.";

export function passwordAccepted(value: string): boolean {
  return value.length >= 6
    && /[A-Z]/.test(value)
    && /[a-z]/.test(value)
    && /\d/.test(value)
    && /[^A-Za-z0-9]/.test(value);
}
