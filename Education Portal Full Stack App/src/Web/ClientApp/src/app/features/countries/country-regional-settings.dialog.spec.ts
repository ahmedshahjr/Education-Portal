import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { dialogRefStub } from '../../shared/testing/dialog-ref-stub';
import { CountryDto, DayOfWeek } from '../../web-api-client';
import { CountryRegionalSettingsDialog } from './country-regional-settings.dialog';

const ID = '0190f3a0-0000-7000-8000-000000000001';
const country = CountryDto.fromJS({
  id: ID,
  code: 'AE',
  name: 'United Arab Emirates',
  languages: ['en', 'ar'],
  defaultLanguage: 'ar',
  timeZoneId: 'Asia/Dubai',
  currencyCode: 'AED',
  currencyDecimals: 2,
  feeTaxRate: 5,
  phonePattern: undefined,
  weekStartDay: 'Monday',
  weekendDays: ['Saturday', 'Sunday'],
});

function render() {
  const dialogRef = dialogRefStub();
  TestBed.configureTestingModule({
    imports: [CountryRegionalSettingsDialog],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: MAT_DIALOG_DATA, useValue: country },
      { provide: MatDialogRef, useValue: dialogRef },
    ],
  });
  const fixture = TestBed.createComponent(CountryRegionalSettingsDialog);
  fixture.detectChanges();
  return { fixture, http: TestBed.inject(HttpTestingController), dialogRef };
}

describe('CountryRegionalSettingsDialog', () => {
  beforeEach(() => TestBed.resetTestingModule());
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('starts from the country\'s saved settings', () => {
    const { fixture } = render();
    expect(fixture.componentInstance.form.getRawValue()).toEqual({
      currencyDecimals: 2,
      feeTaxRate: 5,
      phonePattern: '',
      weekStartDay: DayOfWeek.Monday,
      weekendDays: [DayOfWeek.Saturday, DayOfWeek.Sunday],
    });
  });

  it('saves a Friday weekend and a phone pattern', async () => {
    const { fixture, http, dialogRef } = render();
    const component = fixture.componentInstance;

    component.form.patchValue({ weekStartDay: DayOfWeek.Sunday, weekendDays: [DayOfWeek.Friday, DayOfWeek.Saturday], phonePattern: ' ^\\+971\\d+$ ' });
    component.save();

    const request = http.expectOne({ method: 'PUT', url: `/api/Countries/${ID}/regional-settings` });
    expect(JSON.parse(request.request.body as string)).toEqual({
      id: ID,
      currencyDecimals: 2,
      feeTaxRate: 5,
      phonePattern: '^\\+971\\d+$',
      weekStartDay: 'Sunday',
      weekendDays: ['Friday', 'Saturday'],
    });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => expect(dialogRef.close).toHaveBeenCalledWith(true));
  });

  it('mirrors the server limit of 0 to 100 on the fee tax rate', () => {
    const { fixture, http } = render();
    const component = fixture.componentInstance;

    component.form.patchValue({ feeTaxRate: 100 });
    expect(component.form.controls.feeTaxRate.valid).toBe(true);
    component.form.patchValue({ feeTaxRate: 100.01 });
    component.save();
    http.expectNone({ method: 'PUT', url: `/api/Countries/${ID}/regional-settings` });
    component.form.patchValue({ feeTaxRate: -1 });
    expect(component.form.controls.feeTaxRate.valid).toBe(false);
  });

  it('does not send more than three weekend days', () => {
    const { fixture, http } = render();
    const component = fixture.componentInstance;

    component.form.patchValue({ weekendDays: [DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday] });
    component.save();

    expect(component.form.controls.weekendDays.valid).toBe(false);
    http.expectNone({ method: 'PUT', url: `/api/Countries/${ID}/regional-settings` });
  });

  it('refuses a phone pattern that does not compile, and a pattern of 201 characters', () => {
    const { fixture, http } = render();
    const component = fixture.componentInstance;

    component.form.patchValue({ phonePattern: '(' });
    expect(component.form.controls.phonePattern.hasError('phonePattern')).toBe(true);
    component.save();
    http.expectNone({ method: 'PUT', url: `/api/Countries/${ID}/regional-settings` });

    component.form.patchValue({ phonePattern: 'a'.repeat(200) });
    expect(component.form.controls.phonePattern.valid).toBe(true);
    component.form.patchValue({ phonePattern: 'a'.repeat(201) });
    expect(component.form.controls.phonePattern.valid).toBe(false);
  });

  it('accepts up to three different weekend days, and refuses the same day twice', () => {
    const { fixture, http } = render();
    const component = fixture.componentInstance;

    component.form.patchValue({ weekendDays: [DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday] });
    expect(component.form.controls.weekendDays.valid).toBe(true);

    component.form.patchValue({ weekendDays: [DayOfWeek.Saturday, DayOfWeek.Saturday] });
    expect(component.form.controls.weekendDays.hasError('duplicateDay')).toBe(true);
    component.save();
    http.expectNone({ method: 'PUT', url: `/api/Countries/${ID}/regional-settings` });
  });

  it('shows the server message and keeps the input when a save is refused', async () => {
    const { fixture, http, dialogRef } = render();
    const component = fixture.componentInstance;
    component.form.patchValue({ feeTaxRate: 7 });
    component.save();

    http
      .expectOne({ method: 'PUT', url: `/api/Countries/${ID}/regional-settings` })
      .flush(new Blob([JSON.stringify({ errors: { FeeTaxRate: ['Not the official rate.'] } })]), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.querySelector('[role="alert"]')?.textContent).toContain('Not the official rate.');
    });
    expect(component.form.controls.feeTaxRate.value).toBe(7);
    expect(dialogRef.close).not.toHaveBeenCalled();
  });
});
