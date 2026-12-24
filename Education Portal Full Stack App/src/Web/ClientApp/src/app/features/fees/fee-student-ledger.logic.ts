/** The ledger line kinds the server sends, by name. The label is shown in the screen's language. */
export function ledgerKindLabel(kind: string): string {
  switch (kind) {
    case 'Invoice':
      return $localize`:@@fees.ledger.kindInvoice:Invoice`;
    case 'Receipt':
      return $localize`:@@fees.ledger.kindReceipt:Receipt`;
    case 'Reversal':
      return $localize`:@@fees.ledger.kindReversal:Receipt reversed`;
    default:
      return kind;
  }
}
