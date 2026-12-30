import { expect, vi } from 'vitest';

/** Waits for the confirm dialog, checks that it names the record, and presses its confirm button. */
export async function answerYes(item: string): Promise<void> {
  await vi.waitFor(() => expect(document.querySelector('app-confirm-dialog .mm-confirm__item')?.textContent).toBe(item));
  document.querySelector<HTMLButtonElement>('app-confirm-dialog mat-dialog-actions button:not(.mm-confirm__cancel)')!.click();
}

/** Removes the dialogs a spec left open. Call it after each test. */
export const closeDialogs = () => document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
