import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { answerQuestion, openedDialog, provideRights } from '../../shared/testing/form-test-helpers';
import { buttonWithText, json } from '../../shared/testing/http-test-helpers';
import { AccessRight } from '../../web-api-client';
import { ShiftsPanelComponent } from './shifts-panel.component';

const campuses = [
  { id: 'campus-1', name: 'North' },
  { id: 'campus-2', name: 'South' },
];
const shifts = [
  { id: 's1', campusId: 'campus-1', name: 'Morning', startTime: '08:00:00', endTime: '13:00:00' },
  { id: 's2', campusId: 'campus-2', name: 'Evening', startTime: '14:00:00', endTime: '18:30:00' },
];

async function render(rights: readonly AccessRight[] = Object.values(AccessRight)) {
  TestBed.configureTestingModule({
    imports: [ShiftsPanelComponent],
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRights(...rights)],
  });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(ShiftsPanelComponent);
  fixture.componentRef.setInput('campuses', campuses);
  fixture.detectChanges();
  http.expectOne('/api/Shifts').flush(json(shifts));
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).toContain('Morning');
  });
  return { fixture, http, element };
}

describe('ShiftsPanelComponent', () => {
  beforeEach(() => TestBed.resetTestingModule());
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('lists each shift with its campus and its times without seconds', async () => {
    const { element } = await render();
    expect(element.textContent).toContain('North');
    expect(element.textContent).toContain('18:30');
    expect(element.textContent).not.toContain('18:30:00');
  });

  it('filters the shifts by campus', async () => {
    const { fixture, element } = await render();
    fixture.componentInstance.selectedCampusId.set('campus-2');
    fixture.detectChanges();
    expect(element.textContent).toContain('Evening');
    expect(element.textContent).not.toContain('Morning');
  });

  it('opens the add form on the filtered campus, and reads the shifts again once it is saved', async () => {
    const { fixture, http, element } = await render();
    fixture.componentInstance.selectedCampusId.set('campus-2');
    fixture.detectChanges();
    buttonWithText(element, 'Add shift')!.click();
    const dialog = await openedDialog('app-shift-form-dialog');
    TestBed.inject(MatDialog).openDialogs[0].componentInstance['form'].patchValue({ name: 'Afternoon', startTime: '12:00', endTime: '16:00' });
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    const request = http.expectOne({ method: 'POST', url: '/api/Shifts' });
    expect(JSON.parse(request.request.body as string)).toMatchObject({ campusId: 'campus-2', name: 'Afternoon' });
    request.flush(json('s3'));

    await vi.waitFor(() => http.expectOne('/api/Shifts').flush(json(shifts)));
  });

  it('opens a shift with its saved values', async () => {
    const { element } = await render();

    element.querySelector<HTMLButtonElement>('button[aria-label="Edit Evening"]')!.click();

    const dialog = await openedDialog('app-shift-form-dialog');
    expect(dialog.querySelector<HTMLInputElement>('input[formcontrolname="name"]')!.value).toBe('Evening');
  });

  it('deletes a shift only after the question that names it', async () => {
    const { http, element } = await render();

    element.querySelector<HTMLButtonElement>('button[aria-label="Delete Morning"]')!.click();
    await answerQuestion('Morning', 'Delete');

    http.expectOne({ method: 'DELETE', url: '/api/Shifts/s1' }).flush(null);
    await vi.waitFor(() => http.expectOne('/api/Shifts').flush(json([])));
  });

  it('shows no add, edit or delete button to a user who may only view', async () => {
    const { element } = await render([AccessRight.View]);

    expect(buttonWithText(element, 'Add shift')).toBeUndefined();
    expect(element.querySelectorAll('.mm-crud-actions button')).toHaveLength(0);
  });
});
