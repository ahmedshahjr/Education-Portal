import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Type } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormGroup } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogRef } from '@angular/material/dialog';
import { ActivatedRoute, convertToParamMap, Params, provideRouter, Router } from '@angular/router';
import { expect, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { dialogRefStub } from '../../shared/testing/dialog-ref-stub';
import { json } from '../../shared/testing/http-test-helpers';
import { AccessRight, API_BASE_URL } from '../../web-api-client';

/** Every right a money screen asks for. */
export const ALL_RIGHTS: readonly AccessRight[] = Object.values(AccessRight);

/** The providers of a money screen in a spec: real services, the HTTP boundary, and a user with these rights. */
export const financeProviders = (rights: readonly AccessRight[] = ALL_RIGHTS) => [
  provideRouter([]),
  provideHttpClient(),
  provideHttpClientTesting(),
  { provide: API_BASE_URL, useValue: '' },
  { provide: RightsService, useValue: { can: (_: unknown, right: AccessRight) => rights.includes(right) } },
];

/** The answer of the server when it refuses a request for this reason. */
export const refusal = (reason: string) => [json({ errors: { Field: [reason] } }), { status: 400, statusText: 'Bad Request' }] as const;

/** What a spec does with a drawn form: fill it, send it, and read what it shows. */
function driver(fixture: ComponentFixture<unknown>, element: HTMLElement, form: FormGroup) {
  return {
    element,
    form,
    submit: () => {
      element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
      fixture.detectChanges();
    },
    /** Waits until the form shows this text. */
    shows: (text: string) =>
      vi.waitFor(() => {
        fixture.detectChanges();
        expect(element.textContent).toContain(text);
      }),
  };
}

/** Draws a form dialog on its own, with the data it is opened with. `prepare` sets up the services it reads while it is created. */
export function renderFormDialog<T>(component: Type<T>, data: unknown, prepare: () => void = () => undefined) {
  const dialogRef = dialogRefStub();
  TestBed.configureTestingModule({
    providers: [...financeProviders(), { provide: MAT_DIALOG_DATA, useValue: data }, { provide: MatDialogRef, useValue: dialogRef }],
  });
  prepare();
  const fixture = TestBed.createComponent(component);
  fixture.detectChanges();
  const form = (fixture.componentInstance as { form: FormGroup }).form;
  return { fixture, http: TestBed.inject(HttpTestingController), close: dialogRef.close, ...driver(fixture, fixture.nativeElement as HTMLElement, form) };
}

type FormDialog = Pick<ReturnType<typeof renderFormDialog>, 'http' | 'form' | 'submit' | 'shows' | 'close'>;

/** Sends a form with a wrong value: the message is shown and nothing reaches the server at `url`. */
export async function expectNotSent({ http, form, submit, shows }: Pick<FormDialog, 'http' | 'form' | 'submit' | 'shows'>, value: object, url: string, message: string) {
  form.setValue(value);
  submit();
  await shows(message);
  http.expectNone(url);
}

/** Sends a right form that the server refuses: the reason is shown, what was typed stays and the dialog stays open. */
export async function expectRefusalShown({ http, form, submit, shows, close }: FormDialog, value: object, url: string, reason: string) {
  form.setValue(value);
  submit();
  http.expectOne(url).flush(...refusal(reason));
  await shows(reason);
  expect(form.value).toEqual(value);
  expect(close).not.toHaveBeenCalled();
}

/** Draws a form page on its own, with the parameters its address carries. */
export function renderFormPage<T>(component: Type<T>, params: Params, query: Params) {
  const snapshot = { paramMap: convertToParamMap(params), queryParamMap: convertToParamMap(query) };
  TestBed.configureTestingModule({ providers: [...financeProviders(), { provide: ActivatedRoute, useValue: { snapshot } }] });
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  const fixture = TestBed.createComponent(component);
  fixture.detectChanges();
  const form = (fixture.componentInstance as { form: FormGroup }).form;
  return { fixture, http: TestBed.inject(HttpTestingController), navigate, ...driver(fixture, fixture.nativeElement as HTMLElement, form) };
}

/** The form dialog a page has just opened. */
export async function openedDialog(fixture: ComponentFixture<unknown>) {
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(document.querySelector('mat-dialog-container button[type="submit"]')).not.toBeNull();
  });
  const dialog = TestBed.inject(MatDialog).openDialogs[0];
  const form = (dialog.componentInstance as { form: FormGroup }).form;
  return driver(fixture, document.querySelector<HTMLElement>('mat-dialog-container')!, form);
}

/** Presses the confirm button of the question a page has just asked, and returns the text of the question. */
export async function confirmQuestion(fixture: ComponentFixture<unknown>, label: string): Promise<string> {
  const button = await vi.waitFor(() => {
    fixture.detectChanges();
    const found = Array.from(document.querySelectorAll<HTMLButtonElement>('mat-dialog-container button')).find((b) => b.textContent?.trim() === label);
    expect(found).toBeDefined();
    return found!;
  });
  const text = button.closest('mat-dialog-container')!.textContent!;
  button.click();
  return text;
}
