import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ConfirmDialogData } from './confirm-dialog.component';
import { ConfirmationService } from './confirmation.service';

const DELETE: ConfirmDialogData = {
  kind: 'delete',
  title: 'Delete this vehicle?',
  item: 'LEA-1234',
  message: 'The vehicle is removed from this campus.',
  confirmLabel: 'Delete',
};

const dialog = () => document.querySelector<HTMLElement>('mat-dialog-container');
const button = (text: string) => [...dialog()!.querySelectorAll('button')].find((b) => b.textContent?.trim() === text)!;

const ask = async (data: ConfirmDialogData) => {
  const answer = vi.fn();
  TestBed.inject(ConfirmationService).ask(data).subscribe(answer);
  await TestBed.inject(ApplicationRef).whenStable();
  return answer;
};

describe('ConfirmationService', () => {
  afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove()));

  it('names the record, is announced as an alert and starts on Cancel', async () => {
    await ask(DELETE);

    expect(dialog()!.getAttribute('role')).toBe('alertdialog');
    expect(dialog()!.textContent).toContain('Delete this vehicle?');
    expect(dialog()!.querySelector('.mm-confirm__item')!.textContent).toBe('LEA-1234');
    await vi.waitFor(() => expect(document.activeElement).toBe(button('Cancel')));
  });

  it('answers yes only for the confirm button', async () => {
    const answer = await ask(DELETE);

    button('Delete').click();

    await vi.waitFor(() => expect(answer).toHaveBeenCalledExactlyOnceWith(true));
  });

  it('answers no for Cancel and for Escape', async () => {
    const cancelled = await ask(DELETE);
    button('Cancel').click();
    await vi.waitFor(() => expect(cancelled).toHaveBeenCalledExactlyOnceWith(false));
    await vi.waitFor(() => expect(dialog()).toBeNull());

    const escaped = await ask(DELETE);
    dialog()!.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', keyCode: 27, bubbles: true }));
    await vi.waitFor(() => expect(escaped).toHaveBeenCalledExactlyOnceWith(false));
  });

  it('is red for a step that takes something away and plain for a question', async () => {
    await ask({ ...DELETE, kind: 'warning' });
    expect(button('Delete').classList).toContain('mm-btn-danger');
    button('Cancel').click();
    await vi.waitFor(() => expect(dialog()).toBeNull());

    await ask({ ...DELETE, kind: 'question', item: undefined, confirmLabel: 'Authorize' });
    expect(button('Authorize').classList).not.toContain('mm-btn-danger');
    expect(dialog()!.querySelector('.mm-confirm__item')).toBeNull();
  });
});
