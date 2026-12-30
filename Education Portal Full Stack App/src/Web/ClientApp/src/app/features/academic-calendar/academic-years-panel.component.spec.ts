import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDialog } from '@angular/material/dialog';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { answerQuestion, openedDialog, provideRights } from '../../shared/testing/form-test-helpers';
import { buttonWithText, json } from '../../shared/testing/http-test-helpers';
import { AccessRight } from '../../web-api-client';
import { AcademicYearsPanelComponent } from './academic-years-panel.component';

function type(dialog: HTMLElement, name: string, value: string) {
  const input = dialog.querySelector<HTMLInputElement>(`input[formcontrolname="${name}"]`)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

const YEAR = '0190f3a0-0000-7000-8000-000000000101';
const year = {
  id: YEAR,
  name: '2026-2027',
  startDate: '2026-08-01',
  endDate: '2027-06-30',
  isCurrent: true,
  status: 'Active',
  terms: [
    { id: 't2', name: 'Spring', sequence: 2, startDate: '2027-01-10', endDate: '2027-06-30' },
    { id: 't1', name: 'Autumn', sequence: 1, startDate: '2026-08-01', endDate: '2026-12-20' },
  ],
};

async function render(rights: readonly AccessRight[] = Object.values(AccessRight)) {
  TestBed.configureTestingModule({
    imports: [AcademicYearsPanelComponent],
    providers: [provideHttpClient(), provideHttpClientTesting(), provideNativeDateAdapter(), provideRights(...rights)],
  });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(AcademicYearsPanelComponent);
  fixture.detectChanges();
  http.expectOne('/api/AcademicYears').flush(json([year]));
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).toContain('2026-2027');
  });
  return { fixture, http, element };
}

describe('AcademicYearsPanelComponent', () => {
  beforeEach(() => TestBed.resetTestingModule());
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('lists each year with its status and keeps its dates on the same calendar day', async () => {
    const { fixture, element } = await render();
    const row = fixture.componentInstance.years()![0];

    expect(element.textContent).toContain('Current');
    expect(row.startDate.getDate()).toBe(1);
    expect(row.startDate.getMonth()).toBe(7);
  });

  it('shows the terms of the chosen year in order', async () => {
    const { fixture, element } = await render();
    const panel = fixture.componentInstance;

    panel.selectYear(panel.years()![0]);
    fixture.detectChanges();

    expect(panel.selectedYear()?.terms.map((t) => t.name)).toEqual(['Autumn', 'Spring']);
    expect(element.textContent).toContain('Terms of 2026-2027');
  });

  it('opens the add form, and reads the years again once it is saved', async () => {
    const { http, element } = await render();
    buttonWithText(element, 'Add academic year')!.click();
    const dialog = await openedDialog('app-academic-year-form-dialog');
    type(dialog, 'name', '2027-2028');
    TestBed.inject(MatDialog).openDialogs[0].componentInstance['form'].patchValue({ startDate: new Date(2027, 7, 1), endDate: new Date(2028, 5, 30) });
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    http.expectOne({ method: 'POST', url: '/api/AcademicYears' }).flush(json(YEAR));

    await vi.waitFor(() => http.expectOne('/api/AcademicYears').flush(json([year])));
  });

  it('opens a year and a term with their saved values', async () => {
    const { fixture, element } = await render();
    element.querySelector<HTMLButtonElement>('button[aria-label="Edit 2026-2027"]')!.click();
    const yearForm = await openedDialog('app-academic-year-form-dialog');
    expect(yearForm.querySelector<HTMLInputElement>('input[formcontrolname="name"]')!.value).toBe('2026-2027');
    TestBed.inject(MatDialog).closeAll();

    fixture.componentInstance.selectYear(fixture.componentInstance.years()![0]);
    fixture.detectChanges();
    element.querySelector<HTMLButtonElement>('button[aria-label="Edit Spring"]')!.click();
    const termForm = await openedDialog('app-term-form-dialog');
    expect(termForm.querySelector<HTMLInputElement>('input[formcontrolname="name"]')!.value).toBe('Spring');
  });

  it('deletes a term only after the question that names it', async () => {
    const { fixture, http, element } = await render();
    fixture.componentInstance.selectYear(fixture.componentInstance.years()![0]);
    fixture.detectChanges();

    element.querySelector<HTMLButtonElement>('button[aria-label="Delete Autumn"]')!.click();
    await answerQuestion('Autumn', 'Delete');

    http.expectOne({ method: 'DELETE', url: '/api/AcademicYears/terms/t1' }).flush(null);
    await vi.waitFor(() => http.expectOne('/api/AcademicYears').flush(json([year])));
  });

  it('shows no add, edit or delete button to a user who may only view', async () => {
    const { fixture, element } = await render([AccessRight.View]);
    fixture.componentInstance.selectYear(fixture.componentInstance.years()![0]);
    fixture.detectChanges();

    expect(element.textContent).toContain('Terms of 2026-2027');
    expect(buttonWithText(element, 'Add academic year')).toBeUndefined();
    expect(buttonWithText(element, 'Add term')).toBeUndefined();
    expect(element.querySelectorAll('.mm-crud-actions button')).toHaveLength(0);
  });
});
