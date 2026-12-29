/** The currency of an amount, as the server reports it for the school's country. A school without a country has no code. */
export interface FeeCurrency {
  readonly currencyCode?: string | null;
  readonly currencyDecimals: number;
}

/** An amount with the currency code and the currency's decimals, such as "PKR 1000.00". */
export function formatFeeMoney(amount: number, currency: FeeCurrency | null): string {
  const text = amount.toFixed(currency?.currencyDecimals ?? 2);
  return currency?.currencyCode ? `${currency.currencyCode} ${text}` : text;
}
