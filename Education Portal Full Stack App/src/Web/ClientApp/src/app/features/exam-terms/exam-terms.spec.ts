import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { TestBed } from '@angular/core/testing';
import { FormGroup } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { MatSelectHarness } from '@angular/material/select/testing';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { AccessRight, API_BASE_URL } from '../../web-api-client';
import { ExamResultsPage } from './exam-results.page';
import { ExamTermDetailPage } from './exam-term-detail.page';
import { ExamTermsPage } from './exam-terms.page';
import { MarkSheetPage } from './mark-sheet.page';
import { columnFilterChoices, filterColumn } from '../../shared/testing/column-filter';
import { answerQuestion, openedDialog } from '../../shared/testing/form-test-helpers';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const TERM = '0190f3a0-0000-7000-8000-000000000101';
const PAPER = '0190f3a0-0000-7000-8000-000000000102';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000103';
const SCALE = '0190f3a0-0000-7000-8000-000000000104';
const COURSE = '0190f3a0-0000-7000-8000-000000000105';

function configure(termId?: string) {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      ...(termId === undefined
        ? []
        : [{ provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ termId, paperId: PAPER }) } } }]),
    ],
  });
}

/** Responses are read asynchronously, so the view is checked again until the text appears. */
async function until(fixture: { detectChanges(): void }, element: HTMLElement, text: string): Promise<void> {
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).toContain(text);
  });
}

/** Renders the mark sheet with the given roster rows, and waits until the first student shows. */
async function renderSheet(rows: unknown[], studentName: string) {
  configure(TERM);
  const fixture = TestBed.createComponent(MarkSheetPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http.expectOne(`/api/MarkSheets/${PAPER}`).flush(
    blob({
      paperId: PAPER,
      assessmentId: COURSE,
      courseName: 'Mathematics',
      paperDate: '2026-12-10',
      maximumMarks: 100,
      passingMarks: 40,
      status: 'Draft',
      editable: true,
      classAverage: null,
      passPercentage: null,
      rows,
    })
  );
  const element = fixture.nativeElement as HTMLElement;
  await until(fixture, element, studentName);
  return { fixture, element, http };
}

/** The sheet is read again after a save; the answer is an empty roster, enough for the page to refresh. */
function answerSheetReread(http: HttpTestingController) {
  http.match((r) => r.url === `/api/MarkSheets/${PAPER}`).forEach((r) =>
    r.flush(blob({ paperId: PAPER, assessmentId: COURSE, courseName: 'Mathematics', paperDate: '2026-12-10', maximumMarks: 100, passingMarks: 40, status: 'Draft', editable: true, classAverage: null, passPercentage: null, rows: [] }))
  );
}

const openForm = () => (TestBed.inject(MatDialog).openDialogs[0].componentInstance as { form: FormGroup }).form;
const pressSave = (dialog: HTMLElement) => dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
const pressButton = (element: HTMLElement, text: string) => [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!.click();

function typeInto(element: HTMLElement, selector: string, value: string) {
  const input = element.querySelector<HTMLInputElement | HTMLTextAreaElement>(selector)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

describe('ExamTermsPage', () => {
  async function render(rights: readonly AccessRight[] = []) {
    configure();
    vi.spyOn(TestBed.inject(RightsService), 'can').mockImplementation((_module, right) => rights.includes(right));
    const fixture = TestBed.createComponent(ExamTermsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/ExamTerms').flush(
      blob([{ id: TERM, name: 'Mid-term', academicYear: '2026-2027', campusId: CAMPUS, campusName: 'Main campus', gradingScaleName: 'Standard', paperCount: 3, approvedCount: 1, isPublished: false }])
    );
    http.expectOne('/api/Campuses').flush(blob([{ id: CAMPUS, name: 'Main campus' }]));
    http.expectOne('/api/GradingScales').flush(blob([{ id: SCALE, name: 'Standard', bands: [] }]));
    const element = fixture.nativeElement as HTMLElement;
    await until(fixture, element, 'Mid-term');
    return { fixture, http, element };
  }

  it('lists the exam terms with their paper counts', async () => {
    const { element } = await render();

    expect(element.textContent).toContain('Mid-term');
    expect([...element.querySelectorAll('th')].map((th) => th.textContent?.trim())).toEqual(['Name', 'Academic year', 'Campus', 'Grading scale', 'Approved mark sheets', 'Status', 'Actions']);
    expect(element.textContent).toContain('1/3');
    expect(element.querySelector('app-status-badge')?.textContent).toContain('Not published');
    expect(element.querySelector(`a[href="/exam-terms/${TERM}"]`)?.textContent).toContain('Mid-term');
  });

  it('narrows the terms by their status', async () => {
    const { fixture, element } = await render();
    const link = () => element.querySelector(`a[href="/exam-terms/${TERM}"]`);

    expect(await columnFilterChoices(fixture, 'Status')).toEqual(['Not published']);
    await filterColumn(fixture, 'Status', 'Not published');
    expect(link()).not.toBeNull();
  });

  it('shows only the terms of the campus chosen above the list', async () => {
    const { fixture, element } = await render();
    const page = fixture.componentInstance as unknown as { campusFilter: { set(id: string): void } };

    page.campusFilter.set(COURSE);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(element.querySelector(`a[href="/exam-terms/${TERM}"]`)).toBeNull();
  });

  it('hides the new term button when the signed-in user has no Create right (fails closed)', async () => {
    const { element } = await render();

    expect(element.textContent).not.toContain('New exam term');
  });

  it('adds a term from the dialog, which offers the campuses and scales read here, and reads the terms again', async () => {
    const { http, element } = await render([AccessRight.Create]);
    pressButton(element, 'New exam term');
    const dialog = await openedDialog('app-exam-term-form-dialog');
    openForm().setValue({ name: 'Final', academicYear: '2026-2027', campusId: CAMPUS, gradingScaleId: SCALE });
    expect(dialog.querySelector('mat-select')).not.toBeNull();
    await vi.waitFor(() => expect(dialog.textContent).toContain('Main campus'));

    pressSave(dialog);

    http.expectOne({ method: 'POST', url: '/api/ExamTerms' }).flush(blob(TERM));
    await vi.waitFor(() => http.expectOne({ method: 'GET', url: '/api/ExamTerms' }));
  });
});

describe('ExamTermDetailPage', () => {
  async function render(isPublished = false, rights: readonly AccessRight[] = []) {
    configure(TERM);
    vi.spyOn(TestBed.inject(RightsService), 'can').mockImplementation((_module, right) => rights.includes(right));
    const fixture = TestBed.createComponent(ExamTermDetailPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/ExamTerms').flush(
      blob([{ id: TERM, name: 'Mid-term', academicYear: '2026-2027', campusId: CAMPUS, campusName: 'Main campus', gradingScaleName: 'Standard', paperCount: 0, approvedCount: 0, isPublished }])
    );
    http.expectOne(`/api/ExamTerms/${TERM}/mark-sheets`).flush(blob([]));
    http.expectOne('/api/Courses').flush(blob([{ id: COURSE, name: 'Mathematics', classOfferingId: CAMPUS, teacherId: CAMPUS }]));
    const element = fixture.nativeElement as HTMLElement;
    await until(fixture, element, 'Main campus');
    return { fixture, http, element };
  }

  it('adds a paper from the dialog and reads the term again', async () => {
    const { http, element } = await render(false, [AccessRight.Create]);
    pressButton(element, 'Add paper');
    const dialog = await openedDialog('app-exam-paper-form-dialog');
    openForm().patchValue({ courseId: COURSE, paperDate: new Date(2026, 11, 10) });

    pressSave(dialog);

    const request = http.expectOne({ method: 'POST', url: '/api/ExamTerms/papers' });
    expect(request.request.body).toMatchObject({ examTermId: TERM, courseId: COURSE, paperDate: '2026-12-10' });
    request.flush(PAPER);
    await vi.waitFor(() => http.expectOne('/api/ExamTerms'));
  });

  it('publishes the results only after the question that names the term', async () => {
    const { http, element } = await render(false, [AccessRight.Approve]);
    pressButton(element, 'Publish results');
    http.expectNone((r) => r.method === 'POST');

    await answerQuestion('Mid-term', 'Publish results');

    http.expectOne({ method: 'POST', url: `/api/ExamTerms/${TERM}/publish` }).flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => http.expectOne('/api/ExamTerms'));
  });

  it('offers publishing and adding papers only while the results are not out', async () => {
    const { element } = await render(false, [AccessRight.Approve, AccessRight.Create]);

    expect(element.textContent).toContain('Publish results');
    expect(element.textContent).toContain('Add paper');
    expect(element.textContent).not.toContain('View results');
    expect(element.textContent).not.toContain('Take results back');
  });

  it('takes published results back only with a reason, then reads the term again', async () => {
    const { http, element } = await render(true, [AccessRight.Approve, AccessRight.Create]);
    expect(element.querySelector('app-status-badge')?.textContent).toContain('Published');
    expect(element.textContent).not.toContain('Publish results');
    expect(element.textContent).not.toContain('Add paper');

    pressButton(element, 'Take results back');
    const dialog = await openedDialog('app-exam-reason-dialog');
    typeInto(dialog, 'textarea', '   ');
    pressSave(dialog);
    http.expectNone(`/api/ExamTerms/${TERM}/unpublish`);
    await vi.waitFor(() => expect(dialog.textContent).toContain('Enter the reason.'));

    typeInto(dialog, 'textarea', ' A mark is wrong ');
    pressSave(dialog);
    const request = http.expectOne(`/api/ExamTerms/${TERM}/unpublish`);
    expect(JSON.parse(request.request.body)).toEqual({ examTermId: TERM, reason: 'A mark is wrong' });
    request.flush(blob(null), { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => http.expectOne('/api/ExamTerms'));
  });

  it('shows no publish button without the Approve right', async () => {
    const { element } = await render();

    expect(element.textContent).not.toContain('Publish results');
  });

  it('shows the papers of the term with a link to each mark sheet', async () => {
    configure(TERM);
    const fixture = TestBed.createComponent(ExamTermDetailPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/ExamTerms').flush(blob([]));
    http.expectOne(`/api/ExamTerms/${TERM}/mark-sheets`).flush(
      blob([{ paperId: PAPER, assessmentId: COURSE, courseName: 'Mathematics', paperDate: '2026-12-10', maximumMarks: 100, passingMarks: 40, status: 'Draft', returnRemarks: undefined }])
    );
    http.expectOne('/api/Courses').flush(blob([]));
    const element = fixture.nativeElement as HTMLElement;
    await until(fixture, element, 'Mathematics');

    expect(element.querySelector(`a[href="/exam-terms/${TERM}/mark-sheets/${PAPER}"]`)?.textContent).toContain('Mathematics');
  });
});

describe('MarkSheetPage', () => {
  async function render(sheet: object = {}, rights: readonly AccessRight[] = []) {
    configure(TERM);
    vi.spyOn(TestBed.inject(RightsService), 'can').mockImplementation((_module, right) => rights.includes(right));
    const fixture = TestBed.createComponent(MarkSheetPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne(`/api/MarkSheets/${PAPER}`).flush(
      blob({
        paperId: PAPER,
        assessmentId: COURSE,
        courseName: 'Mathematics',
        paperDate: '2026-12-10',
        maximumMarks: 100,
        passingMarks: 40,
        status: 'Submitted',
        returnRemarks: undefined,
        editable: false,
        classAverage: 62.5,
        passPercentage: 80,
        termPublished: false,
        rows: [{ studentId: CAMPUS, studentName: 'Sara Khan', obtainedMarks: 35, passed: false }],
        ...sheet,
      })
    );
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Sara Khan');
    });
    return { fixture, element, http };
  }

  it('shows the roster with the result of each student and the class average', async () => {
    const { element } = await render();

    expect(element.textContent).toContain('Failed');
    expect(element.textContent).toContain('Class average 62.5');
  });

  it('reopens an approved sheet with a reason', async () => {
    const { element, http } = await render({ status: 'Approved' }, [AccessRight.Approve]);

    pressButton(element, 'Reopen for correction');
    const dialog = await openedDialog('app-exam-reason-dialog');
    typeInto(dialog, 'textarea', 'Wrong total');
    pressSave(dialog);

    const request = http.expectOne('/api/MarkSheets/reopen');
    expect(JSON.parse(request.request.body)).toEqual({ examPaperId: PAPER, reason: 'Wrong total' });
  });

  it('sends a submitted sheet back with remarks for the teacher, and reads the sheet again', async () => {
    const { element, http } = await render({}, [AccessRight.Approve]);

    pressButton(element, 'Send back');
    const dialog = await openedDialog('app-exam-reason-dialog');
    pressSave(dialog);
    http.expectNone('/api/MarkSheets/return');
    await vi.waitFor(() => expect(dialog.textContent).toContain('Say what must be corrected.'));
    typeInto(dialog, 'textarea', ' Check question 4 ');
    pressSave(dialog);

    const request = http.expectOne('/api/MarkSheets/return');
    expect(JSON.parse(request.request.body)).toEqual({ examPaperId: PAPER, remarks: 'Check question 4' });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => http.expectOne(`/api/MarkSheets/${PAPER}`));
  });

  it.each([
    ['the results are published', { status: 'Approved', termPublished: true }, [AccessRight.Approve]],
    ['the user has no Approve right', { status: 'Approved' }, []],
    ['the sheet is not approved', { status: 'Submitted' }, [AccessRight.Approve]],
  ])('offers no reopening while %s', async (_case, sheet, rights) => {
    const { element } = await render(sheet, rights);

    expect(element.textContent).not.toContain('Reopen for correction');
  });

  it('offers no approve or send-back step without the Approve right', async () => {
    const { element } = await render();

    expect(element.textContent).not.toContain('Approve');
    expect(element.textContent).not.toContain('Send back');
    expect(element.textContent).not.toContain('Send for review');
  });
});

describe('MarkSheetPage roster entry', () => {
  const STUDENT_A = '0190f3a0-0000-7000-8000-000000000201';
  const STUDENT_B = '0190f3a0-0000-7000-8000-000000000202';

  function renderEditable() {
    return renderSheet(
      [
        { studentId: STUDENT_A, studentName: 'Sara Khan', obtainedMarks: 35, passed: false },
        { studentId: STUDENT_B, studentName: 'Omar Ali', obtainedMarks: null, passed: false },
      ],
      'Sara Khan'
    );
  }

  function markBox(element: HTMLElement, studentName: string): HTMLInputElement {
    return element.querySelector<HTMLInputElement>(`input[aria-label="${studentName}"]`)!;
  }

  function saveButton(element: HTMLElement): HTMLButtonElement {
    return [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Save marks'))!;
  }

  it('shows a mark box per student with the saved mark, and no save until a mark changes', async () => {
    const { element } = await renderEditable();

    expect(markBox(element, 'Sara Khan').value).toBe('35');
    expect(markBox(element, 'Omar Ali').value).toBe('');
    expect(saveButton(element).disabled).toBe(true);
  });

  it('refuses a mark above the maximum before any request is sent', async () => {
    const { fixture, element, http } = await renderEditable();

    typeInto(element, `input[aria-label="Sara Khan"]`, '120');
    fixture.detectChanges();

    expect(element.textContent).toContain('Enter a mark from 0 to 100.');
    expect(saveButton(element).disabled).toBe(true);
    http.expectNone((r) => r.method === 'PUT');
  });

  it('sends each changed mark to the score endpoint and then reads the sheet again', async () => {
    const { fixture, element, http } = await renderEditable();

    typeInto(element, `input[aria-label="Omar Ali"]`, '64');
    fixture.detectChanges();
    saveButton(element).click();

    const request = http.expectOne(`/api/Scores/${COURSE}/students/${STUDENT_B}`);
    expect(request.request.method).toBe('PUT');
    expect(JSON.parse(request.request.body as string)).toEqual({ value: 64 });
    request.flush(null);
    answerSheetReread(http);
  });
});

describe('MarkSheetPage remarks, columns and absent or exempt', () => {
  const STUDENT_A = '0190f3a0-0000-7000-8000-000000000201';
  const STUDENT_B = '0190f3a0-0000-7000-8000-000000000202';

  const ROWS = [
    {
      studentId: STUDENT_A,
      studentName: 'Sara Khan',
      rollNumber: '12',
      admissionNumber: 'ADM-0012',
      obtainedMarks: 35,
      grade: 'F',
      passed: false,
      isAbsent: false,
      isExempt: false,
      remarks: 'Needs practice',
    },
    { studentId: STUDENT_B, studentName: 'Omar Ali', rollNumber: '13', obtainedMarks: null, passed: false, isAbsent: false, isExempt: false },
  ];

  function renderEditable() {
    return renderSheet(ROWS, 'Sara Khan');
  }

  function saveButton(element: HTMLElement): HTMLButtonElement {
    return [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Save marks'))!;
  }

  it('shows the roll number, admission number and grade of each student on the roster', async () => {
    const { element } = await renderEditable();

    const headers = [...element.querySelectorAll('table thead th')].map((th) => th.textContent?.trim());
    expect(headers).toEqual(expect.arrayContaining(['Roll #', 'Admission #', 'Grade']));
    const sara = [...element.querySelectorAll('tbody tr')].find((tr) => tr.textContent?.includes('Sara Khan'))!;
    expect(sara.textContent).toContain('12');
    expect(sara.textContent).toContain('ADM-0012');
    expect(sara.textContent).toContain('F');
  });

  it('shows the saved remark of a student in the remarks box', async () => {
    const { element } = await renderEditable();

    expect(element.querySelector<HTMLInputElement>('input[aria-label="Sara Khan remarks"]')!.value).toBe('Needs practice');
  });

  it('sends a changed remark with the mark of the same student', async () => {
    const { fixture, element, http } = await renderEditable();

    typeInto(element, 'input[aria-label="Omar Ali"]', '64');
    typeInto(element, 'input[aria-label="Omar Ali remarks"]', 'Good effort');
    fixture.detectChanges();
    saveButton(element).click();

    const request = http.expectOne(`/api/Scores/${COURSE}/students/${STUDENT_B}`);
    expect(JSON.parse(request.request.body as string)).toEqual({ value: 64, remarks: 'Good effort' });
    request.flush(null);
    answerSheetReread(http);
  });

  it('disables the mark box of an absent student and saves the absent flag with no mark', async () => {
    const { fixture, element, http } = await renderEditable();

    const select = await TestbedHarnessEnvironment.loader(fixture).getHarness(
      MatSelectHarness.with({ selector: '[aria-label="Sara Khan absent or exempt"]' })
    );
    await select.clickOptions({ text: 'Absent' });
    fixture.detectChanges();

    expect(element.querySelector<HTMLInputElement>('input[aria-label="Sara Khan"]')!.disabled).toBe(true);
    saveButton(element).click();

    const request = http.expectOne(`/api/Scores/${COURSE}/students/${STUDENT_A}`);
    expect(JSON.parse(request.request.body as string)).toEqual({ value: 0, absent: true });
    request.flush(null);
    answerSheetReread(http);
  });

  it('sends an exempt flag with no mark', async () => {
    const { fixture, element, http } = await renderEditable();

    const select = await TestbedHarnessEnvironment.loader(fixture).getHarness(
      MatSelectHarness.with({ selector: '[aria-label="Sara Khan absent or exempt"]' })
    );
    await select.clickOptions({ text: 'Exempt' });
    fixture.detectChanges();
    saveButton(element).click();

    const request = http.expectOne(`/api/Scores/${COURSE}/students/${STUDENT_A}`);
    expect(JSON.parse(request.request.body as string)).toEqual({ value: 0, exempt: true });
    request.flush(null);
    answerSheetReread(http);
  });
});

describe('ExamResultsPage', () => {
  const student = {
    studentId: CAMPUS,
    studentName: 'Ali Raza',
    rollNumber: '7',
    admissionNumber: 'ADM-0007',
    classLevel: 'Class5',
    sectionName: 'Blue',
    subjects: [
      { subject: 'Mathematics', obtained: 45, maximum: 50, passed: true },
      { subject: 'Physics', obtained: 20, maximum: 50, passed: false },
    ],
    total: 65,
    maximum: 100,
    percentage: 65,
    passed: false,
    grade: 'B',
    gradePoints: 3,
    attendancePercentage: 92.5,
  };

  async function render(canExport: boolean) {
    configure(TERM);
    if (canExport) {
      TestBed.overrideProvider(RightsService, { useValue: { can: () => true } });
    }
    const fixture = TestBed.createComponent(ExamResultsPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http
      .expectOne(`/api/ExamTerms/${TERM}/results`)
      .flush(blob([student, { ...student, studentId: COURSE, studentName: 'Sana Iqbal', classLevel: 'Class6', sectionName: null, passed: true }]));
    const element = fixture.nativeElement as HTMLElement;
    await until(fixture, element, 'Ali Raza');
    return { fixture, http, element };
  }

  it('shows the numbers, class, marks, grade, result and attendance of each student', async () => {
    const { element } = await render(false);

    const cells = [...element.querySelectorAll('tbody tr')[0].querySelectorAll('td')].map((td) => td.textContent?.trim());
    expect(cells).toEqual(['7', 'ADM-0007', 'Ali Raza', 'Class 5 - Blue', 'Mathematics 45/50, Physics 20/50', '65/100', '65%', 'B (3)', 'Not passed', '92.5%', 'Preview']);
    expect(element.querySelector('tbody a')?.getAttribute('href')).toBe(`/exam-reports?term=${TERM}&student=${CAMPUS}`);
    expect(element.textContent).not.toContain('Download PDF');
  });

  it('narrows the list by class and by pass or fail', async () => {
    const { fixture, element } = await render(false);
    const page = fixture.componentInstance as unknown as { classSection: { set(v: string): void } };

    page.classSection.set('Class 6');
    await until(fixture, element, 'Sana Iqbal');
    expect(element.textContent).not.toContain('Ali Raza');

    page.classSection.set('');
    fixture.detectChanges();
    await filterColumn(fixture, 'Result', 'Not passed');
    await until(fixture, element, 'Ali Raza');
    expect(element.textContent).not.toContain('Sana Iqbal');
  });

  it('offers the downloads only with the Export right', async () => {
    const without = await render(false);
    expect(without.element.textContent).not.toContain('Download');
    expect(without.element.textContent).not.toContain('Export broadsheet');

    TestBed.resetTestingModule();
    const { http, element } = await render(true);
    [...element.querySelectorAll<HTMLButtonElement>('tbody button')][0].click();
    http
      .expectOne(`/api/ExamTerms/${TERM}/results/${CAMPUS}/pdf`)
      .flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }), { headers: { 'Content-Type': 'application/pdf' } });
    expect(element.textContent).toContain('Download report cards (ZIP)');
  });
});

describe('MarkSheetPage history', () => {
  it('shows who took each review step, with the reason given', async () => {
    const { fixture, element, http } = await renderSheet([{ studentId: CAMPUS, studentName: 'Sara Khan' }], 'Sara Khan');

    http.expectOne(`/api/MarkSheets/${PAPER}/history`).flush(
      blob([{ action: 'Returned', byName: 'Amna Ali', at: '2026-12-11T09:00:00Z', remarks: 'Check question 4' }])
    );

    await until(fixture, element, 'Check question 4');
    expect(element.textContent).toContain('Sent back');
    expect(element.textContent).toContain('Amna Ali');
    expect(element.textContent).toContain('Max marks');
  });
});
