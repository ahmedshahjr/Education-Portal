import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { HostelRollCallComponent } from './hostel-roll-call.component';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const ROOM = '0190f3a0-0000-7000-8000-000000000011';
const BED_ONE = '0190f3a0-0000-7000-8000-000000000030';
const BED_TWO = '0190f3a0-0000-7000-8000-000000000031';

const openRows = [
  { allocationId: BED_ONE, studentId: '0190f3a0-0000-7000-8000-000000000020', studentName: 'Ali Khan', present: null },
  { allocationId: BED_TWO, studentId: '0190f3a0-0000-7000-8000-000000000021', studentName: 'Sara Ahmed', present: null },
];

const recordedRows = openRows.map((row) => ({ ...row, present: true }));

/** Renders the roll call of one room and answers its first request with the given rows. */
async function render(rows: unknown[]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture: ComponentFixture<HostelRollCallComponent> = TestBed.createComponent(HostelRollCallComponent);
  fixture.componentRef.setInput('roomId', ROOM);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  const request = await vi.waitFor(() => http.expectOne((r) => r.url === `/api/Hostel/rooms/${ROOM}/roll-call`));
  expect(request.request.method).toBe('GET');
  request.flush(blob(rows));
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(fixture.componentInstance.rows().length).toBe(rows.length);
  });
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

afterEach(() => {
  TestBed.resetTestingModule();
});

describe('HostelRollCallComponent', () => {
  it('lists each open bed with its student and starts every boarder present', async () => {
    const { element, fixture } = await render(openRows);

    const names = [...element.querySelectorAll('mat-checkbox')].map((box) => box.textContent?.trim());
    expect(names).toEqual(['Ali Khan', 'Sara Ahmed']);
    expect(fixture.componentInstance.isPresent(BED_ONE)).toBe(true);
    expect(fixture.componentInstance.isPresent(BED_TWO)).toBe(true);
    expect([...element.querySelectorAll('button')].at(-1)?.textContent?.trim()).toBe('Record roll call');
  });

  it('records the marks the user chose, one per bed, and shows the recorded state', async () => {
    const { fixture, http, element } = await render(openRows);

    fixture.componentInstance.setPresent(BED_TWO, false);
    fixture.detectChanges();
    [...element.querySelectorAll('button')].at(-1)!.click();

    const post = await vi.waitFor(() => http.expectOne({ method: 'POST', url: `/api/Hostel/rooms/${ROOM}/roll-call` }));
    expect(JSON.parse(post.request.body as string)).toEqual({
      roomId: ROOM,
      marks: [
        { allocationId: BED_ONE, present: true },
        { allocationId: BED_TWO, present: false },
      ],
    });
    post.flush(blob(2));

    const reload = await vi.waitFor(() => http.expectOne((r) => r.url === `/api/Hostel/rooms/${ROOM}/roll-call`));
    reload.flush(blob(recordedRows));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.componentInstance.recorded()).toBe(true);
    });
    fixture.detectChanges();
    expect([...element.querySelectorAll('button')].map((b) => b.textContent?.trim())).not.toContain('Record roll call');
    expect(element.textContent).toContain('The roll call for today is recorded.');
  });

  it('shows the marks already recorded today instead of the default', async () => {
    const { fixture } = await render([
      { ...openRows[0], present: false },
      { ...openRows[1], present: true },
    ]);

    expect(fixture.componentInstance.isPresent(BED_ONE)).toBe(false);
    expect(fixture.componentInstance.isPresent(BED_TWO)).toBe(true);
    expect(fixture.componentInstance.recorded()).toBe(true);
  });

  it('says so when no boarder holds a bed in the room', async () => {
    const { element } = await render([]);

    expect(element.textContent).toContain('No boarder holds a bed in this room.');
    expect(element.querySelector('button')).toBeNull();
  });

  it("shows a boarder's past marks on request", async () => {
    const { fixture, http, element } = await render(openRows);

    element.querySelector<HTMLButtonElement>('button')!.click();
    const request = await vi.waitFor(() => http.expectOne((r) => r.url === `/api/Hostel/students/${openRows[0].studentId}/roll-calls`));
    request.flush(blob([{ date: '2026-12-20', roomNumber: 'RC-1', present: false }]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Past roll calls of Ali Khan');
    });
    expect(element.textContent).toContain('RC-1');
    expect(element.textContent).toContain('Absent');
  });
});
