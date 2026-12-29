/** An amount with the school's currency code and its decimals, for example `PKR 1800.00`. A school without a country has no code. */
export function moneyText(amount: number, currencyCode: string | null | undefined, decimals: number): string {
  const text = amount.toFixed(decimals);
  return currencyCode ? `${currencyCode} ${text}` : text;
}
