import { Component, signal } from '@angular/core';
import { FormControl, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { FormInputComponent, FormSelectOption } from './form-input.component';

@Component({
  imports: [FormInputComponent],
  template: `<app-form-input label="Password" type="password" fieldId="pw" [revealable]="revealable()" [control]="control" />`,
})
class HostComponent {
  readonly control = new FormControl('secret', { nonNullable: true });
  readonly revealable = signal(true);
}

@Component({
  imports: [FormInputComponent],
  template: `
    <app-form-input label="Notes" type="textarea" fieldId="notes" [rows]="4" [required]="true" [control]="notes" />
    <app-form-input label="Status" type="select" fieldId="status" [options]="options" [control]="status" />
    <app-form-input label="Birth date" type="date" fieldId="dob" [control]="dob" />
  `,
})
class VariantsHostComponent {
  readonly notes = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(5)] });
  readonly status = new FormControl('active', { nonNullable: true });
  readonly dob = new FormControl<Date | null>(null);
  readonly options: readonly FormSelectOption[] = [
    { value: 'active', label: 'Active' },
    { value: 'archived', label: 'Archived' },
  ];
}

describe('FormInputComponent password reveal', () => {
  it('shows a password as dots and offers an eye button to show it', async () => {
    const fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    expect(element.querySelector<HTMLInputElement>('input')!.type).toBe('password');
    expect(element.querySelector('button[aria-label="Show password"]')).not.toBeNull();
  });

  it('shows the password as text after the eye button is pressed, and hides it again', async () => {
    const fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    element.querySelector<HTMLButtonElement>('button[aria-label="Show password"]')!.click();
    fixture.detectChanges();

    expect(element.querySelector<HTMLInputElement>('input')!.type).toBe('text');
    expect(element.querySelector('button[aria-label="Hide password"]')).not.toBeNull();

    element.querySelector<HTMLButtonElement>('button[aria-label="Hide password"]')!.click();
    fixture.detectChanges();

    expect(element.querySelector<HTMLInputElement>('input')!.type).toBe('password');
  });

  it('puts the eye button inside the input box, in the field suffix slot', async () => {
    const fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    const button = element.querySelector('button[aria-label="Show password"]')!;
    expect(button.closest('.mat-mdc-form-field-icon-suffix')).not.toBeNull();
    expect(button.closest('.mat-mdc-form-field-infix')).toBeNull();
  });

  it('shows no eye button when the field is not revealable', async () => {
    const fixture = TestBed.createComponent(HostComponent);
    fixture.componentInstance.revealable.set(false);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('button[aria-label="Show password"]')).toBeNull();
  });

  it('uses dynamic subscript sizing so multi-line hints never overlap the next field', async () => {
    const fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.mat-mdc-form-field-subscript-dynamic-size')).not.toBeNull();
  });
});

describe('FormInputComponent variants (UI-2.3)', () => {
  it('renders textarea, select, and date inputs with external bold labels and plain validation messages', () => {
    TestBed.configureTestingModule({ providers: [provideNativeDateAdapter()] });
    const fixture = TestBed.createComponent(VariantsHostComponent);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelector('textarea#notes')).not.toBeNull();
    expect(el.querySelector('mat-select#status')).not.toBeNull();
    expect(el.querySelector('input#dob')).not.toBeNull();
    expect(el.querySelector('.mm-field__req')?.textContent?.trim()).toBe('*');

    fixture.componentInstance.notes.setValue('123456');
    fixture.componentInstance.notes.markAsTouched();
    fixture.detectChanges();
    expect(el.querySelector('mat-error')?.textContent?.trim()).toContain('too long');
  });
});
