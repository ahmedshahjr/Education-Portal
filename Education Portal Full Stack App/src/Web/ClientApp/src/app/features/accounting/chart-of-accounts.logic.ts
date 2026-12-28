import { AccountType, LedgerAccountDto } from '../../web-api-client';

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

/** The filters above the chart (EDP-44). An empty search, no type, leaf only off and status All filter nothing. */
export interface AccountFilter {
  readonly search: string;
  readonly type: AccountType | null;
  readonly leafOnly: boolean;
  readonly status: 'all' | 'active' | 'inactive';
}

/** True when any filter narrows the list, so the tree opens into one flat list of the matches. */
export function accountFilterIsActive(filter: AccountFilter): boolean {
  return filter.search.trim() !== '' || filter.type !== null || filter.leafOnly || filter.status !== 'all';
}

/**
 * The accounts to show. With no filter, the tree shows every account except those under a collapsed parent. With a filter,
 * it shows the matching accounts in one list, by number, and ignores the collapsed parents.
 */
export function visibleAccounts(
  accounts: readonly LedgerAccountDto[],
  collapsed: ReadonlySet<string>,
  filter: AccountFilter,
): LedgerAccountDto[] {
  if (accountFilterIsActive(filter)) {
    const search = filter.search.trim().toLowerCase();
    return accounts.filter(
      (a) =>
        (search === '' || a.code.toLowerCase().includes(search) || a.name.toLowerCase().includes(search)) &&
        (filter.type === null || a.type === filter.type) &&
        (!filter.leafOnly || a.isPostingLeaf) &&
        (filter.status === 'all' || (filter.status === 'active') === a.isActive),
    );
  }

  const byId = new Map(accounts.map((a) => [a.id, a]));
  const hidden = (account: LedgerAccountDto): boolean => {
    for (let parent = account.parentId ? byId.get(account.parentId) : undefined; parent; parent = parent.parentId ? byId.get(parent.parentId) : undefined) {
      if (collapsed.has(parent.id)) {
        return true;
      }
    }
    return false;
  };
  return accounts.filter((a) => !hidden(a));
}

/** True when another account names this one as its parent, so the tree can open and close it. */
export function hasChildAccounts(accounts: readonly LedgerAccountDto[], id: string): boolean {
  return accounts.some((a) => a.parentId === id);
}

