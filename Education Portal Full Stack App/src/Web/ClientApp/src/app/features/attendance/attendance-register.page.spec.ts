import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { ApplicationRef } from '@angular/core';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { dateKey } from '../academic-calendar/academic-calendar.logic';
import { API_BASE_URL, AttendanceStatus } from '../../web-api-client';
import { AttendanceRegisterPage } from './attendance-register.page';
import { AttendanceRollComponent } from './attendance-roll.component';
import { By } from '@angular/platform-browser';
import { todayKey } from './attendance-register.logic';
import { RightsService } from '../../core/rights/rights.service';
import { AccessRight, ClassLevel, ModuleCode } from '../../web-api-client';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const SECTION = '0190f3a0-0000-7000-8000-000000000001';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const ALI = '0190f3a0-0000-7000-8000-000000000011';
const SARA = '0190f3a0-0000-7000-8000-000000000012';

interface RollRow {
  studentId: string;
  name: string;
  status: AttendanceStatus;
  remarks: string;
}

interface Host {
  form: { setValue(value: unknown): void; markAllAsTouched(): void };
}

/** The opened roll, which is drawn once a register is open. */
interface Roll {
  rows(): readonly RollRow[];
  setStatus(studentId: string, status: AttendanceStatus): void;
  setRemarks(studentId: string, remarks: string): void;
  correctionReason: { set(value: string): void };
}

const roll = (fixture: ComponentFixture<AttendanceRegisterPage>) =>
  fixture.debugElement.query(By.directive(AttendanceRollComponent)).componentInstance as unknown as Roll;

/** The daily register as the server answers it, with every student Present and no saved register. */
function dailyRegister(overrides: Record<string, unknown> = {}) {
  return {
    sectionId: SECTION,
    sectionName: 'Grade 5 - A',
    campusId: CAMPUS,
    date: todayKey(),
    registerId: null,
    saved: false,
    locked: false,
    students: [
      { studentId: ALI, name: 'Ali Khan', status: 'Present', remarks: null },
      { studentId: SARA, name: 'Sara Khan', status: 'Present', remarks: null },
    ],
    counts: { present: 2, absent: 0, late: 0, excused: 0, halfDay: 0, percentage: 100 },
    ...overrides,
  };
}

/** A principal's rights: view and approve attendance, and view the campus and staff lists. */
const PRINCIPAL_RIGHTS = [
  { module: ModuleCode.Attendance, rights: [AccessRight.View, AccessRight.Approve] },
  { module: ModuleCode.Campus, rights: [AccessRight.View] },
  { module: ModuleCode.Staff, rights: [AccessRight.View] },
];

const section = (sectionId: string, level: ClassLevel, name: string) => ({ sectionId, name, level, academicYear: '2026-27', campusId: CAMPUS, campusName: 'Main' });
const ONE_SECTION = [section(SECTION, ClassLevel.Class5, 'A')];

async function render(query: Record<string, string> = {}, rights = PRINCIPAL_RIGHTS, sections = ONE_SECTION) {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(query) } } },
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  TestBed.inject(RightsService).load().subscribe();
  http.expectOne('/api/Users/me/rights').flush(
    blob({ modules: rights.map((m) => ({ module: m.module, rights: m.rights.map((right) => ({ right, allCampuses: true, campusIds: [] })) })), isParent: false, isPrincipal: false })
  );
  await vi.waitFor(() => expect(TestBed.inject(RightsService).loaded()).toBe(true));
  const fixture = TestBed.createComponent(AttendanceRegisterPage);
  fixture.detectChanges();
  // The lists load as soon as the page opens, unless it opens on a linked section.
  if (!query['sectionId']) {
    http.match((r) => r.url.startsWith('/api/AttendanceRegisters')).forEach((request) => request.flush([]));
  }
  http.expectOne((r) => r.url.startsWith('/api/Sections')).flush(blob(sections));
  fixture.detectChanges();
  return {
    fixture,
    http,
    element: fixture.nativeElement as HTMLElement,
    host: fixture.componentInstance as unknown as Host,
  };
}

function button(element: HTMLElement, label: string): HTMLButtonElement {
  return [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(label)) as HTMLButtonElement;
}

/** Picks the course and the day, presses Open register and answers the roll the server sends. */
/** Opens one saved register and clicks its View audit button, so the audit dialog opens. */
async function openViewAudit() {
  const ctx = await render();
  await openRegister(ctx, dailyRegister(), todayKey(), [unlockedSavedRow()]);
  await vi.waitFor(() => {
    ctx.fixture.detectChanges();
    expect(ctx.element.textContent).toContain('Hina Khan');
  });
  const audit = Array.from((ctx.element as HTMLElement).querySelectorAll('button')).filter((b) => b.textContent?.trim() === 'View audit');
  audit[0].click();
  return ctx;
}

async function openRegister(
  ctx: Awaited<ReturnType<typeof render>>,
  body: Record<string, unknown> = dailyRegister(),
  date: string = todayKey(),
  saved: unknown[] = []
) {
  ctx.host.form.setValue({ sectionId: SECTION, date });
  ctx.fixture.detectChanges();
  button(ctx.element, 'Open register').click();
  ctx.http
    .expectOne((r) => r.url === '/api/AttendanceRegisters/daily' && r.method === 'GET')
    .flush(body);
  ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters' && r.method === 'GET').flush(saved);
  await vi.waitFor(() => {
    ctx.fixture.detectChanges();
    expect(ctx.element.textContent).toContain('Ali Khan');
  });
}

/** One saved, unlocked register of today in the list (EDP-33 row actions). */
function unlockedSavedRow() {
  return {
    registerId: 'reg-1',
    sectionId: SECTION,
    sectionName: 'Grade 5 - A',
    campusId: CAMPUS,
    date: todayKey(),
    counts: { present: 2, absent: 0, late: 0, excused: 0, halfDay: 0, percentage: 100 },
    locked: false,
    markedBy: 'Hina Khan',
    campusName: 'Main Campus',
  };
}

describe('AttendanceRegisterPage', () => {
  it('names each section with its class, so two sections called A can be told apart', async () => {
    const { fixture } = await render({}, PRINCIPAL_RIGHTS, [
      section(SECTION, ClassLevel.Class5, 'A'),
      section('0190f3a0-0000-7000-8000-000000000002', ClassLevel.Class6, 'A'),
    ]);

    // The generated client reads the sections from a Blob, which completes over several macrotasks.
    for (let i = 0; i < 5; i++) {
      await new Promise((resolve) => setTimeout(resolve));
    }
    const loader = TestbedHarnessEnvironment.loader(fixture);
    const select = await loader.getHarness(MatSelectHarness.with({ selector: '[formcontrolname="sectionId"]' }));
    await select.open();
    const options = await Promise.all((await select.getOptions()).map((option) => option.getText()));

    expect(options).toEqual(['Class 5 - A', 'Class 6 - A']);
  });

  it('opens the roll with every student present and the attendance percentage', async () => {
    const ctx = await render();

    await openRegister(ctx);

    const text = ctx.element.textContent ?? '';
    expect(text).toContain('Sara Khan');
    expect(text).toContain('Present 2, absent 0');
    expect(text).toContain('Attendance 100%');
    expect(text).toContain('not saved yet');
  });

  it('opens the register of the section and day it is linked to from My Teaching Day', async () => {
    const ctx = await render({ sectionId: SECTION, date: todayKey() });

    ctx.http
      .expectOne((r) => r.url.includes('/api/AttendanceRegisters/daily') && r.params.get('sectionId') === SECTION)
      .flush(dailyRegister());
    await vi.waitFor(() => {
      ctx.fixture.detectChanges();
      expect(ctx.element.textContent).toContain('Sara Khan');
    });
  });

  it('lists only my own sections from a lesson, and opens directly when there is one', async () => {
    const ctx = await render({ mine: '1', date: todayKey() });

    ctx.http
      .expectOne('/api/TeacherPortal/my-registers')
      .flush([{ sectionId: SECTION, sectionName: 'Grade 5 - A', saved: false, locked: false }]);
    ctx.http
      .expectOne((r) => r.url.includes('/api/AttendanceRegisters/daily') && r.params.get('sectionId') === SECTION)
      .flush(dailyRegister());
    await vi.waitFor(() => {
      ctx.fixture.detectChanges();
      expect(ctx.element.textContent).toContain('Sara Khan');
    });
  });

  it('shows the closed-day notice and does not allow saving on a locked day', async () => {
    const ctx = await render();

    await openRegister(ctx, dailyRegister({ locked: true }));

    expect(ctx.element.textContent).toContain('closed for attendance');
    expect(button(ctx.element, 'Save register').disabled).toBe(true);
  });

  it('refuses a future date in the form and sends no request for it', async () => {
    const ctx = await render();
    const tomorrow = dateKey(new Date(Date.now() + 24 * 60 * 60 * 1000));

    ctx.host.form.setValue({ sectionId: SECTION, date: tomorrow });
    ctx.host.form.markAllAsTouched();
    ctx.fixture.detectChanges();

    expect(ctx.element.textContent).toContain('cannot be marked for a future date');
    expect(button(ctx.element, 'Open register').disabled).toBe(true);
    ctx.http.expectNone((r) => r.url.includes('/api/AttendanceRegisters/daily'));
  });

  it('saves the changed statuses and remarks as the whole roll', async () => {
    const ctx = await render();
    await openRegister(ctx);
    const [ali, sara] = roll(ctx.fixture).rows();

    roll(ctx.fixture).setStatus(sara.studentId, AttendanceStatus.Absent);
    roll(ctx.fixture).setRemarks(sara.studentId, ' Unwell ');
    ctx.fixture.detectChanges();
    button(ctx.element, 'Save register').click();

    const save = ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters/daily' && r.method === 'PUT');
    expect(save.request.body).toEqual({
      sectionId: SECTION,
      date: todayKey(),
      marks: [
        { studentId: ali.studentId, status: 'Present' },
        { studentId: sara.studentId, status: 'Absent', remarks: 'Unwell' },
      ],
    });
    save.flush(ali.studentId);
    ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters/daily' && r.method === 'GET').flush(dailyRegister({ saved: true }));
    ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters' && r.method === 'GET').flush([]);
  });

  it('keeps the same remarks field while the user types in it', async () => {
    const ctx = await render();
    await openRegister(ctx);
    const field = () => ctx.element.querySelector<HTMLInputElement>('tr.mat-mdc-row input')!;
    const before = field();

    before.value = 'Unw';
    before.dispatchEvent(new Event('input'));
    await ctx.fixture.whenStable();

    expect(field()).toBe(before);
  });

  it('asks for a reason before a saved status is changed, and sends it with the change', async () => {
    const ctx = await render();
    await openRegister(ctx, dailyRegister({ saved: true, registerId: 'register-1' }));
    const sara = roll(ctx.fixture).rows()[1];

    roll(ctx.fixture).setStatus(sara.studentId, AttendanceStatus.Absent);
    ctx.fixture.detectChanges();
    expect(ctx.element.textContent).toContain('Reason for the change');
    expect(button(ctx.element, 'Save register').disabled).toBe(true);

    roll(ctx.fixture).correctionReason.set('Confirmed by the parent');
    ctx.fixture.detectChanges();
    expect(button(ctx.element, 'Save register').disabled).toBe(false);
    button(ctx.element, 'Save register').click();

    const save = ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters/daily' && r.method === 'PUT');
    expect((save.request.body as { correctionReason?: string }).correctionReason).toBe('Confirmed by the parent');
    save.flush('register-1');
    ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters/daily' && r.method === 'GET').flush(dailyRegister({ saved: true }));
    ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters' && r.method === 'GET').flush([]);
  });

  it('shows a locked register read only and unlocks it from the principal lock button', async () => {
    const ctx = await render();
    await openRegister(ctx, dailyRegister({ saved: true, registerId: 'register-1', registerLocked: true }));

    expect(ctx.element.textContent).toContain('locked by the principal');
    expect(button(ctx.element, 'Save register').disabled).toBe(true);

    expect(button(ctx.element, 'Unlock register').disabled).toBe(true);
    const reason = [...ctx.element.querySelectorAll<HTMLInputElement>('input')].find((i) => i.closest('mat-form-field')?.textContent?.includes('Reason for the unlock'));
    expect(reason).not.toBeNull();
    reason!.value = '  Biometric punch arrived late  ';
    reason!.dispatchEvent(new Event('input'));
    ctx.fixture.detectChanges();

    button(ctx.element, 'Unlock register').click();
    const unlock = ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters/lock' && r.method === 'PUT');
    expect(unlock.request.body).toEqual({ registerId: 'register-1', locked: false, reason: 'Biometric punch arrived late' });
    unlock.flush(null);
    ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters/daily' && r.method === 'GET').flush(dailyRegister({ saved: true, registerId: 'register-1' }));
    ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters' && r.method === 'GET').flush([]);
  });

  it('lists each saved register with its Half day and Excused counts', async () => {
    const ctx = await render();
    ctx.host.form.setValue({ sectionId: SECTION, date: todayKey() });
    ctx.fixture.detectChanges();
    button(ctx.element, 'Open register').click();
    ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters/daily' && r.method === 'GET').flush(dailyRegister());
    ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters' && r.method === 'GET').flush([
      {
        registerId: 'reg-1',
        sectionId: SECTION,
        sectionName: 'Grade 5 - A',
        campusId: CAMPUS,
        date: todayKey(),
        counts: { present: 5, absent: 1, late: 0, excused: 2, halfDay: 3, percentage: 80 },
      },
    ]);
    await vi.waitFor(() => {
      ctx.fixture.detectChanges();
      expect(ctx.element.textContent).toContain('Half day');
    });
    expect(ctx.element.textContent).toContain('Excused');
  });

  it('shows the holiday banner and marks a student on approved leave in the roll', async () => {
    const ctx = await render();

    await openRegister(
      ctx,
      dailyRegister({
        holidayTitle: 'Founders Day',
        students: [
          { studentId: ALI, name: 'Ali Khan', status: 'Present', remarks: null, onApprovedLeave: false },
          { studentId: SARA, name: 'Sara Khan', status: 'Present', remarks: null, onApprovedLeave: true },
        ],
      })
    );

    const text = ctx.element.textContent ?? '';
    expect(text).toContain('This day is a holiday: Founders Day.');
    expect(text).toContain('(on approved leave)');
    expect(text.split('(on approved leave)')).toHaveLength(2);
  });

  it('lists each saved register with its state and who marked it', async () => {
    const ctx = await render();

    await openRegister(ctx, dailyRegister(), todayKey(), [
      {
        registerId: 'reg-1',
        sectionId: SECTION,
        sectionName: 'Grade 5 - A',
        campusId: CAMPUS,
        date: todayKey(),
        counts: { present: 2, absent: 0, late: 0, excused: 0, halfDay: 0, percentage: 100 },
        locked: true,
        markedBy: 'Hina Khan',
        campusName: 'Main Campus',
      },
    ]);

    await vi.waitFor(() => {
      ctx.fixture.detectChanges();
      expect(ctx.element.textContent).toContain('Hina Khan');
    });
    expect(ctx.element.textContent).toContain('Main Campus');
    expect(ctx.element.textContent).toContain('Marked by');
    expect(ctx.element.textContent).toContain('Locked');
  });

  it('shows each student\'s roll number on the roll', async () => {
    const ctx = await render();

    await openRegister(
      ctx,
      dailyRegister({
        students: [
          { studentId: ALI, name: 'Ali Khan', status: 'Present', remarks: null, onApprovedLeave: false, rollNumber: '7' },
          { studentId: SARA, name: 'Sara Khan', status: 'Present', remarks: null, onApprovedLeave: false, rollNumber: null },
        ],
      })
    );

    const rows = Array.from((ctx.element as HTMLElement).querySelectorAll('tbody tr'));
    expect(rows[0].querySelector('td')?.textContent?.trim()).toBe('7');
    expect(rows[1].querySelector('td')?.textContent?.trim()).toBe('');
  });

  it('lists the sections not yet marked and opens one from its Open button', async () => {
    const ctx = await render();
    const SECOND = '0190f3a0-0000-7000-8000-000000000002';

    await openRegister(ctx);
    ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters/unmarked' && r.method === 'GET').flush([
      { sectionId: SECOND, sectionName: 'Grade 6 - B', campusId: CAMPUS, campusName: 'Main Campus' },
    ]);
    await vi.waitFor(() => {
      ctx.fixture.detectChanges();
      expect(ctx.element.textContent).toContain('Grade 6 - B');
    });

    const open = Array.from((ctx.element as HTMLElement).querySelectorAll('button')).filter((b) => b.textContent?.trim() === 'Open');
    open[open.length - 1].click();

    ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters/daily' && r.params.get('sectionId') === SECOND).flush(dailyRegister({ sectionId: SECOND, sectionName: 'Grade 6 - B' }));
  });

  it('leaves the campus, section and date columns out of the audit dialog, whose title names them', async () => {
    const ctx = await openViewAudit();

    const correction = { changedAt: '2026-12-23T08:00:00Z', campusName: 'Main', sectionName: 'Grade 5 - A', date: todayKey(), studentName: 'Ali', oldStatus: 'Absent', newStatus: 'Late', reason: 'Bus' };
    await vi.waitFor(() => {
      ctx.fixture.detectChanges();
      const requests = ctx.http.match((r) => r.url === '/api/AttendanceRegisters/corrections' && r.params.get('from') === todayKey());
      expect(requests.length).toBeGreaterThan(0);
      requests.forEach((r) => r.flush([correction]));
    });
    await vi.waitFor(() => {
      TestBed.inject(ApplicationRef).tick();
      const dialogs = document.querySelectorAll('app-attendance-audit-dialog');
      const headers = Array.from(dialogs[dialogs.length - 1]?.querySelectorAll('th') ?? [], (th) => th.textContent?.trim());
      expect(headers).toContain('Reason');
      expect(headers).not.toContain('Campus');
      expect(headers).not.toContain('Section');
      expect(headers).not.toContain('Date');
    });
  });

  it('shows the correction log of one saved register from its View audit button', async () => {
    const ctx = await openViewAudit();

    // The dialog loads its own corrections for the register's day; it is drawn once Angular checks it.
    await vi.waitFor(() => {
      ctx.fixture.detectChanges();
      const requests = ctx.http.match((r) => r.url === '/api/AttendanceRegisters/corrections' && r.params.get('sectionId') === SECTION && r.params.get('from') === todayKey() && r.params.get('to') === todayKey());
      expect(requests.length).toBe(1);
      requests[0].flush([]);
    });
    await vi.waitFor(() => expect(document.querySelector('app-attendance-audit-dialog')).not.toBeNull());
  });

  it('shows only the lock changes of the register\'s own day in its audit dialog', async () => {
    const ctx = await openViewAudit();

    const dayLock = { changedAt: '2026-12-23T08:00:00Z', campusId: CAMPUS, campusName: 'Main', sectionId: SECTION, sectionName: 'Grade 5 - A', date: todayKey(), locked: true, reason: 'Today lock', changedBy: 'Ms. Nadia' };
    const otherDayLock = { ...dayLock, date: '2000-01-01', locked: false, reason: 'Other day unlock' };
    await vi.waitFor(() => {
      ctx.fixture.detectChanges();
      const requests = ctx.http.match((r) => r.url === '/api/AttendanceRegisters/lock-history');
      expect(requests.length).toBeGreaterThan(0);
      requests.forEach((r) => r.flush([dayLock, otherDayLock]));
    });
    await vi.waitFor(() => {
      TestBed.inject(ApplicationRef).tick();
      const dialog = document.querySelector('app-attendance-audit-dialog')?.textContent ?? '';
      expect(dialog).toContain('Today lock');
      expect(dialog).not.toContain('Other day unlock');
    });
  });

  it('locks a saved register from its row Lock button and reloads the list', async () => {
    const ctx = await render();
    await openRegister(ctx, dailyRegister(), todayKey(), [unlockedSavedRow()]);
    await vi.waitFor(() => {
      ctx.fixture.detectChanges();
      expect(ctx.element.textContent).toContain('Hina Khan');
    });

    const lock = Array.from((ctx.element as HTMLElement).querySelectorAll('button')).filter((b) => b.textContent?.trim() === 'Lock');
    lock[0].click();

    const put = ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters/lock' && r.method === 'PUT');
    expect(put.request.body).toMatchObject({ registerId: 'reg-1', locked: true });
    put.flush(null);
    ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters' && r.method === 'GET').flush([]);
  });

  it('lists the registers as soon as the page opens, without opening a section', async () => {
    const ctx = await render();

    expect(ctx.element.textContent).toContain('No saved registers yet');
  });

  it('asks for no campus or staff list and offers no lock to someone without those rights', async () => {
    const ctx = await render({}, [{ module: ModuleCode.Attendance, rights: [AccessRight.View] }]);
    await openRegister(ctx, dailyRegister({ saved: true, registerId: 'reg-1' }), todayKey(), [unlockedSavedRow()]);

    ctx.http.expectNone((r) => r.url.startsWith('/api/Campuses') || r.url.startsWith('/api/UserDetails'));
    expect(button(ctx.element, 'Lock register')).toBeUndefined();
    expect([...ctx.element.querySelectorAll('button')].some((b) => b.textContent?.trim() === 'Lock')).toBe(false);
  });

  it('shows the lock history with the reason of each unlock', async () => {
    const ctx = await render();
    await openRegister(ctx, dailyRegister({ saved: true, registerId: 'register-1' }));

    ctx.http.expectOne((r) => r.url === '/api/AttendanceRegisters/lock-history' && r.method === 'GET').flush([
      { changedAt: '2026-12-23T08:00:00Z', campusId: CAMPUS, campusName: 'Main', sectionId: SECTION, sectionName: 'Grade 5 - A', date: todayKey(), locked: false, reason: 'Biometric punch arrived late', changedBy: 'Ms. Nadia' },
    ]);
    ctx.fixture.detectChanges();

    expect(ctx.element.textContent).toContain('Lock history');
    expect(ctx.element.textContent).toContain('Biometric punch arrived late');
    expect(ctx.element.textContent).toContain('Unlocked');
  });
});
