/** The limits of an account number and name, mirrored from the server (LedgerAccount, ContactRules-style: ENG rule, client mirror). */
export const ACCOUNT_CODE_PATTERN = /^[0-9]{4,8}$/;
export const ACCOUNT_NAME_MAX_LENGTH = 100;

/** True when the account number has 4 to 8 digits, the same rule the server applies (CreateLedgerAccountCommandValidator). */
export function isValidAccountCode(code: string): boolean {
  return ACCOUNT_CODE_PATTERN.test(code);
}

/** True when the name is not blank and at most 100 characters after trimming, as the server checks it. */
export function isValidAccountName(name: string): boolean {
  const trimmed = name.trim();
  return trimmed.length > 0 && trimmed.length <= ACCOUNT_NAME_MAX_LENGTH;
}

/** The indentation of an account in the tree, in rem: each tier one step deeper than its parent. */
export function accountIndent(tier: number): string {
  return `${Math.max(0, tier - 1) * 1.25}rem`;
}
