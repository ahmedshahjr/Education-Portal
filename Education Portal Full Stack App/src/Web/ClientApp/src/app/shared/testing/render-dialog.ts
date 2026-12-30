import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef, Provider, Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { expect, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { dialogRefStub } from './dialog-ref-stub';

/** Draws a form dialog with its data and nothing answered yet; `providers` adds what else it needs. `type` fills an input and `submit` presses Save, as the user does. */
export function renderDialog<T>(dialog: Type<T>, data: unknown, providers: Provider[] = []) {
  const dialogRef = dialogRefStub();
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: MAT_DIALOG_DATA, useValue: data },
      { provide: MatDialogRef, useValue: dialogRef },
      ...providers,
    ],
  });
  const fixture = TestBed.createComponent(dialog);
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  return {
    fixture,
    element,
    http: TestBed.inject(HttpTestingController),
    close: dialogRef.close,
    type: (name: string, value: string) => typeInto(element, name, value),
    submit: () => {
      element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
      fixture.detectChanges();
    },
  };
}

/** Waits until a page has opened the dialog with this selector and its fields are ready, then returns it. */
export async function openedDialog(selector: string): Promise<HTMLElement> {
  await vi.waitFor(() => expect(document.querySelector(selector)).not.toBeNull());
  await TestBed.inject(ApplicationRef).whenStable();
  return document.querySelector<HTMLElement>(selector)!;
}

/** Chooses an option of a select by its text, as the user does. */
export async function pickOption(host: HTMLElement, name: string, text: string): Promise<void> {
  let option: HTMLElement | undefined;
  await vi.waitFor(() => {
    // A select without options does not open, so it is pressed again until its options have arrived.
    if (!document.querySelector('mat-option')) {
      host.querySelector<HTMLElement>(`mat-select[formcontrolname="${name}"]`)!.click();
    }
    option = [...document.querySelectorAll<HTMLElement>('mat-option')].find((item) => item.textContent?.trim() === text);
    expect(option).toBeDefined();
  });
  option!.click();
  await TestBed.inject(ApplicationRef).whenStable();
}

/** Types a value into a field, as the user does. */
export function typeInto(host: HTMLElement, name: string, value: string): void {
  const input = host.querySelector<HTMLInputElement>(`[formcontrolname="${name}"]`)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}
