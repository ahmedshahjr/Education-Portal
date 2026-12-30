import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { expect, vi } from 'vitest';

/** A dialog opens in the overlay, outside the page's element, so a spec reads it from the document. */
const container = () => document.querySelector<HTMLElement>('mat-dialog-container');

/** Waits for the dialog a click opened, and draws it. */
export async function openedDialog(): Promise<HTMLElement> {
  await vi.waitFor(() => {
    TestBed.inject(ApplicationRef).tick();
    expect(container()).not.toBeNull();
  });
  return container()!;
}

/** Waits until the dialog is closed. */
export async function dialogClosed(): Promise<void> {
  await vi.waitFor(() => {
    TestBed.inject(ApplicationRef).tick();
    expect(container()).toBeNull();
  });
}

/** Types into the field with this control name, as a user does. */
export function typeInto(element: HTMLElement, controlName: string, value: string): void {
  const input = element.querySelector<HTMLInputElement | HTMLTextAreaElement>(`:is(input, textarea)[formcontrolname="${controlName}"]`)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

/** Presses Save in the open form dialog and draws the result. */
export function saveDialog(): void {
  container()!.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
  TestBed.inject(ApplicationRef).tick();
}

/** The text of the errors the open dialog shows now, under its fields and above them. */
export function dialogErrors(): string {
  TestBed.inject(ApplicationRef).tick();
  return [...container()!.querySelectorAll('mat-error, [role="alert"]')].map((error) => error.textContent?.trim()).join(' | ');
}

/** Waits for the confirm step, checks which record it names, and answers it. */
export async function answerConfirm(item: string, confirm: boolean): Promise<void> {
  await vi.waitFor(() => {
    TestBed.inject(ApplicationRef).tick();
    expect(document.querySelector('.mm-confirm__item')?.textContent).toBe(item);
  });
  document.querySelector<HTMLButtonElement>(confirm ? '.mm-confirm__actions .mat-mdc-unelevated-button' : '.mm-confirm__cancel')!.click();
}

/** Removes what a spec left open. */
export function removeOverlays(): void {
  document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
}
