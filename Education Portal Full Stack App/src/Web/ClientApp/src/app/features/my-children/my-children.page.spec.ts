import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { ModulesService } from '../../core/modules/modules.service';
import { API_BASE_URL, ModuleCode } from '../../web-api-client';
import { MyChildrenPage } from './my-children.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const children = [
  { id: 'c-1', firstName: 'Ali', middleName: null, lastName: 'Khan', userType: 'Student', phone: null },
  { id: 'c-2', firstName: 'Zara', middleName: null, lastName: 'Khan', userType: 'Student', phone: null },
];

const summaries = [
  { id: 'c-1', firstName: 'Ali', lastName: 'Khan', classLevel: 'Class1', campusName: 'Main campus' },
];

const attendanceAli = [
  { sectionId: 'k-1', sectionName: 'Math', counts: { present: 8, absent: 1, late: 0, excused: 1, halfDay: 0, percentage: 90 } },
];

const feesAli = {
  currencyCode: 'PKR',
  totalDue: 600,
  overdue: 0,
  paidThisYear: 400,
  invoices: [
    {
      id: 'i-1',
      number: 'INV-2026-0001',
      studentId: 'c-1',
      campusId: 'p-1',
      academicYear: '2026-27',
      billingPeriod: '2026-04',
      dueDate: '2026-04-05',
      gross: 1000,
      discount: 0,
      net: 1000,
      lateFine: 0,
      paid: 400,
      balance: 600,
      status: 'PartiallyPaid',
    },
    {
      id: 'i-2',
      number: 'INV-2025-0007',
      studentId: 'c-1',
      campusId: 'p-1',
      academicYear: '2025-26',
      billingPeriod: '2025-04',
      dueDate: '2025-04-05',
      gross: 800,
      discount: 0,
      net: 800,
      lateFine: 0,
      paid: 800,
      balance: 0,
      status: 'Paid',
    },
  ],
  receipts: [
    {
      id: 'r-1',
      number: 'RCP-0001',
      invoiceId: 'i-1',
      invoiceNumber: 'INV-2026-0001',
      campusId: 'p-1',
      amount: 400,
      method: 'Cash',
      receivedOn: '2026-04-10',
      reference: null,
      reversed: false,
    },
  ],
};

const homeworkAli = [
  {
    id: 'h-1',
    courseId: 'k-1',
    courseName: 'Math',
    campusId: 'p-1',
    title: 'Fractions worksheet',
    instructions: null,
    publishedAt: '2026-12-21T09:00:00Z',
    dueAt: '2026-12-24T09:00:00Z',
    submissionMode: 'DigitalUpload',
    completion: 'Incomplete',
    isLate: true,
    worksheets: [{ id: 'w-1', fileName: 'fractions.pdf', contentType: 'application/pdf', sizeBytes: 10 }],
  },
  {
    id: 'h-2',
    courseId: 'k-1',
    courseName: 'Math',
    campusId: 'p-1',
    title: 'Reading log',
    instructions: null,
    publishedAt: '2026-12-21T09:00:00Z',
    dueAt: '2026-12-28T09:00:00Z',
    submissionMode: 'DigitalUpload',
    completion: null,
    isLate: false,
    worksheets: [],
  },
];

/** Requests go out after the previous reply has been read, which is asynchronous, so wait for each one to appear. */
const expectRequest = (http: HttpTestingController, url: string) =>
  vi.waitFor(() => http.expectOne((request) => request.url.replace(/\?$/, '') === url));

/** Clicks the Fees tab. */
const openFeesTab = (element: HTMLElement) => {
  const tab = [...element.querySelectorAll<HTMLElement>('[role="tab"]')].find((t) => t.textContent?.includes('Fees'));
  tab?.click();
};

/** The text of the invoices list, without the receipts. */
const invoiceList = (element: HTMLElement) => element.querySelector('[aria-label="Invoices"]')?.textContent ?? '';

/** Loads the children, their attendance, homework and fees, and opens the Fees tab with the invoices listed. */
const loadFeesTab = async (view: ReturnType<typeof setup>) => {
  const { fixture, http, element } = view;
  fixture.detectChanges();
  (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
  (await expectRequest(http, '/api/Parents/me/child-summaries')).flush(json(summaries));
  (await expectRequest(http, '/api/Parents/me/children/c-1/attendance')).flush(json(attendanceAli));
  (await expectRequest(http, '/api/Parents/me/children/c-1/homework')).flush(json(homeworkAli));
  (await expectRequest(http, '/api/Parents/me/children/c-1/fees')).flush(json(feesAli));

  await vi.waitFor(async () => {
    await fixture.whenStable();
    fixture.detectChanges();
    openFeesTab(element);
    fixture.detectChanges();
    expect(invoiceList(element)).toContain('INV-2026-0001');
  });
  return view;
};

/** Clicks View details on the invoice INV-2026-0001. */
const viewFirstInvoice = (element: HTMLElement) => {
  const row = [...element.querySelectorAll<HTMLElement>('[aria-label="Invoices"] li')].find((li) => li.textContent?.includes('INV-2026-0001'));
  [...row!.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('View details'))?.click();
};

/** Answers a request with a 403 refusal, as the server does for another child or school. */
const refuseWith403 = async (http: HttpTestingController, url: string) =>
  (await expectRequest(http, url)).flush(json({ title: 'Forbidden', status: 403, detail: 'Not allowed' }), {
    status: 403,
    statusText: 'Forbidden',
  });

/** The read-only receipt detail section, by its heading. */
const receiptDetailText = (element: HTMLElement) =>
  element.querySelector('#receipt-detail-heading')?.closest('section')?.textContent ?? '';

/** Picks an option of the filter whose label contains `label`. Angular Material draws the options in an overlay on the body. */
const pickFilter = async (fixture: ComponentFixture<unknown>, element: HTMLElement, label: string, option: string) => {
  const field = [...element.querySelectorAll<HTMLElement>('mat-form-field')].find((f) => f.textContent?.includes(label));
  field?.querySelector<HTMLElement>('.mat-mdc-select-trigger')?.click();
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect([...document.querySelectorAll('mat-option')].some((o) => o.textContent?.trim() === option)).toBe(true);
  });
  [...document.querySelectorAll<HTMLElement>('mat-option')].find((o) => o.textContent?.trim() === option)?.click();
  await fixture.whenStable();
  fixture.detectChanges();
};

/** Types a calendar date into the datepicker field with this label, as the picker's own text box takes it (MM/dd/yyyy). */
const typeDate = (element: HTMLElement, label: string, iso: string) => {
  const input = [...element.querySelectorAll<HTMLInputElement>('mat-form-field input')].find((el) => el.closest('mat-form-field')?.textContent?.includes(label));
  expect(input).toBeDefined();
  const [year, month, day] = iso.split('-');
  input!.value = `${month}/${day}/${year}`;
  input!.dispatchEvent(new Event('input'));
  input!.dispatchEvent(new Event('change'));
};

/** Types into a form control of the page by its name. */
const typeInto = (element: HTMLElement, name: string, value: string) => {
  const input = element.querySelector<HTMLInputElement | HTMLTextAreaElement>(`[formcontrolname="${name}"]`);
  expect(input).not.toBeNull();
  input!.value = value;
  input!.dispatchEvent(new Event('input'));
};

/** Opens the Leave requests tab and waits for its form. */
const openLeaveTab = async (fixture: ComponentFixture<MyChildrenPage>, element: HTMLElement) => {
  const tab = [...element.querySelectorAll<HTMLElement>('[role="tab"]')].find((el) => el.textContent?.includes('Leave requests'));
  tab?.click();
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.querySelector('[formcontrolname="reason"]')).not.toBeNull();
  });
};

/** Answers the first child's page with nothing in it, so a leave test starts from the leave tab. */
/** Answers the requests the child page makes on load, with the given published results for the selected child. */
const midTerm = {
  examTermId: 't-1',
  examTermName: 'Mid Term',
  academicYear: '2026-27',
  subjects: [{ subject: 'Math', obtained: 80, maximum: 100, passed: true }],
  total: 80,
  maximum: 100,
  percentage: 80,
};

const flushChildPage = async (http: HttpTestingController, results: unknown[], leaves: unknown[] = []) => {
  (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
  (await expectRequest(http, '/api/Parents/me/child-summaries')).flush(json(summaries));
  (await expectRequest(http, '/api/Parents/me/children/c-1/attendance')).flush(json([]));
  (await expectRequest(http, '/api/Parents/me/children/c-1/homework')).flush(json([]));
  (await expectRequest(http, '/api/Parents/me/children/c-1/results')).flush(json(results));
  (await expectRequest(http, '/api/Parents/me/children/c-1/timetable')).flush(json([]));
  (await expectRequest(http, '/api/Parents/me/children/c-1/leave-requests')).flush(json(leaves));
};

const flushChildPageEmpty = (http: HttpTestingController) => flushChildPage(http, []);

/** Fills in the leave form with the two days and the reason, and submits it. */
const submitLeaveForm = (fixture: ComponentFixture<MyChildrenPage>, element: HTMLElement, firstDay: string, lastDay: string, reason: string) => {
  typeDate(element, 'First day', firstDay);
  typeDate(element, 'Last day', lastDay);
  typeInto(element, 'reason', reason);
  fixture.detectChanges();
  element.querySelector('form')!.dispatchEvent(new Event('submit'));
};

/** Answers the requests a parent's page makes for the first child, with her fees. */
const flushAliPageWithFees = async (http: HttpTestingController) => {
  (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
  (await expectRequest(http, '/api/Parents/me/child-summaries')).flush(json(summaries));
  (await expectRequest(http, '/api/Parents/me/children/c-1/attendance')).flush(json(attendanceAli));
  (await expectRequest(http, '/api/Parents/me/children/c-1/homework')).flush(json(homeworkAli));
  (await expectRequest(http, '/api/Parents/me/children/c-1/fees')).flush(json(feesAli));
};

/** Sets the modules the school has on, before the page reads them (the Fees tab and its request depend on the Fees module). */
const allTabModules = [ModuleCode.Students, ModuleCode.Fees, ModuleCode.Attendance, ModuleCode.Exams, ModuleCode.Timetable, ModuleCode.Lms, ModuleCode.ParentCommunication];
const setup = (modules: ModuleCode[] = allTabModules) => {
  TestBed.configureTestingModule({
    imports: [MyChildrenPage],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  TestBed.inject(ModulesService).set(modules);
  const fixture = TestBed.createComponent(MyChildrenPage);
  return { fixture, http: TestBed.inject(HttpTestingController), element: fixture.nativeElement as HTMLElement };
};

/** Waits until the page has settled, then runs the expectations, retrying until they pass. */
const waitForPage = (fixture: ComponentFixture<MyChildrenPage>, check: () => Promise<void>) =>
  vi.waitFor(async () => {
    await fixture.whenStable();
    fixture.detectChanges();
    await check();
  });

/** Stubs the browser's file save, and returns the spy on the link click that starts it. */
const spyOnFileSave = () => {
  const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
  vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:file');
  vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined);
  return click;
};

/** Waits until the browser has started the file save stubbed by spyOnFileSave. */
const waitForFileSave = (click: ReturnType<typeof spyOnFileSave>) =>
  vi.waitFor(() => {
    expect(click).toHaveBeenCalled();
  });

/** Waits until the page shows the text. */
const waitForText = (fixture: ComponentFixture<MyChildrenPage>, element: HTMLElement, text: string) =>
  vi.waitFor(async () => {
    await fixture.whenStable();
    fixture.detectChanges();
    expect(element.textContent ?? '').toContain(text);
  });

describe('MyChildrenPage', () => {
  it('hides the academic tabs and asks for none of them when academic notices are off', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
    (await expectRequest(http, '/api/Parents/me/child-summaries')).flush(
      json([{ ...summaries[0], receivesAcademicNotices: false, receivesFinancialNotices: true }]),
    );
    (await expectRequest(http, '/api/Parents/me/children/c-1/fees')).flush(json(feesAli));
    await fixture.whenStable();
    fixture.detectChanges();

    const tabs = [...element.querySelectorAll('[role="tab"]')].map((t) => t.textContent?.trim());
    expect(tabs).toContain('Fees');
    expect(tabs).not.toContain('Attendance');
    expect(tabs).not.toContain('Leave requests');
    http.expectNone((request) => request.url.includes('/attendance') || request.url.includes('/homework'));
  });

  it('shows the first linked child attendance and homework', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    await flushAliPageWithFees(http);

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const text = element.textContent ?? '';
      expect(text).toContain('Ali Khan');
      expect(text).toContain('Math');
      expect(text).toContain('Present 8');
      expect(text).toContain('90%');
    });
  });

  it('shows the teacher verdict and a late tag on each homework row, or not marked yet', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    await flushAliPageWithFees(http);

    [...element.querySelectorAll<HTMLElement>('[role="tab"]')].find((el) => el.textContent?.includes('Homework'))?.click();
    fixture.detectChanges();
    await waitForText(fixture, element, 'Reading log');

    const rows = [...element.querySelectorAll<HTMLElement>('[aria-label="Homework"] li')];
    expect(rows[0].textContent).toContain('Status: Incomplete');
    expect(rows[0].textContent).toContain('Handed in late');
    expect(rows[1].textContent).toContain('Status: Not marked yet');
    expect(rows[1].textContent).not.toContain('Handed in late');
  });

  it('downloads the newest homework file of the selected child from the homework row', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    await flushAliPageWithFees(http);
    const click = spyOnFileSave();

    [...element.querySelectorAll<HTMLElement>('[role="tab"]')].find((el) => el.textContent?.includes('Homework'))?.click();
    fixture.detectChanges();
    await waitForText(fixture, element, 'Fractions worksheet');
    [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Download homework file'))?.click();

    (await expectRequest(http, '/api/Parents/me/children/c-1/homework/h-1/files')).flush(json([
      { id: 'f-1', fileName: 'essay.pdf', contentType: 'application/pdf', sizeBytes: 10 },
    ]));
    (await expectRequest(http, '/api/Parents/me/children/c-1/homework/h-1/files/f-1')).flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }));

    await waitForFileSave(click);
    click.mockRestore();
  });

  it('downloads a teacher worksheet of the selected child from the homework row', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    await flushAliPageWithFees(http);
    const click = spyOnFileSave();

    [...element.querySelectorAll<HTMLElement>('[role="tab"]')].find((el) => el.textContent?.includes('Homework'))?.click();
    fixture.detectChanges();
    await waitForText(fixture, element, 'fractions.pdf');
    [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('fractions.pdf'))?.click();

    (await expectRequest(http, '/api/Parents/me/children/c-1/homework/h-1/worksheets/w-1')).flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }));

    await waitForFileSave(click);
    click.mockRestore();
  });

  it('shows the household header with the class and campus of the selected child', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
    (await expectRequest(http, '/api/Parents/me/child-summaries')).flush(json(summaries));
    (await expectRequest(http, '/api/Parents/me/children/c-1/attendance')).flush(json([]));
    (await expectRequest(http, '/api/Parents/me/children/c-1/homework')).flush(json([]));
    (await expectRequest(http, '/api/Parents/me/children/c-1/fees')).flush(json(feesAli));
    (await expectRequest(http, '/api/Parents/me/children/c-1/results')).flush(json([]));
    (await expectRequest(http, '/api/Parents/me/children/c-1/timetable')).flush(json([]));
    (await expectRequest(http, '/api/Parents/me/children/c-1/leave-requests')).flush(json([]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const header = element.querySelector('[aria-label="Household"]')?.textContent ?? '';
      expect(header).toContain('Ali Khan');
      expect(header).toContain('Class 1');
      expect(header).toContain('Main campus');
    });
  });

  it('loads the other child when the parent switches, and shows only that child data', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
    (await expectRequest(http, '/api/Parents/me/child-summaries')).flush(json(summaries));
    (await expectRequest(http, '/api/Parents/me/children/c-1/attendance')).flush(json(attendanceAli));
    (await expectRequest(http, '/api/Parents/me/children/c-1/homework')).flush(json(homeworkAli));

    fixture.componentInstance['select']('c-2');
    (await expectRequest(http, '/api/Parents/me/children/c-2/attendance')).flush(json([]));
    (await expectRequest(http, '/api/Parents/me/children/c-2/homework')).flush(json([]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const text = element.textContent ?? '';
      expect(text).toContain('No attendance recorded yet');
      expect(text).not.toContain('Fractions worksheet');
    });
  });

  it('ignores a late reply for the child the parent has already left', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
    (await expectRequest(http, '/api/Parents/me/child-summaries')).flush(json(summaries));
    (await expectRequest(http, '/api/Parents/me/children/c-1/attendance')).flush(json(attendanceAli));
    const aliHomework = await expectRequest(http, '/api/Parents/me/children/c-1/homework');

    fixture.componentInstance['select']('c-2');
    (await expectRequest(http, '/api/Parents/me/children/c-2/attendance')).flush(json([]));
    (await expectRequest(http, '/api/Parents/me/children/c-2/homework')).flush(json([]));
    aliHomework.flush(json(homeworkAli));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent ?? '').not.toContain('Fractions worksheet');
    });
  });

  it('shows the empty state when no child is linked', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json([]));
    (await expectRequest(http, '/api/Parents/me/child-summaries')).flush(json([]));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent ?? '').toContain('No students linked yet');
    });
  });

  it('shows the linked child fees with the balance, the receipt and the download button', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    await flushAliPageWithFees(http);

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const tab = [...element.querySelectorAll<HTMLElement>('[role="tab"]')].find((t) => t.textContent?.includes('Fees'));
      tab?.click();
      fixture.detectChanges();
      const text = element.textContent ?? '';
      expect(text).toContain('INV-2026-0001');
      expect(text).toContain('Balance 600.00');
      expect(text).toContain('RCP-0001');
      expect(text).toContain('Download PDF');
    });
  });
  it('shows the balance summary in the campus currency and narrows the invoices by status on the client', async () => {
    const { fixture, element } = await loadFeesTab(setup());
    const text = element.textContent ?? '';
    expect(text).toContain('Total due');
    expect(text).toContain('600.00 PKR');
    expect(text).toContain('Paid this year');
    expect(invoiceList(element)).toContain('INV-2025-0007');

    await pickFilter(fixture, element, 'Status', 'Paid');
    expect(invoiceList(element)).toContain('INV-2025-0007');
    expect(invoiceList(element)).not.toContain('INV-2026-0001');

    await pickFilter(fixture, element, 'Status', 'Open');
    expect(invoiceList(element)).toContain('INV-2026-0001');
    expect(invoiceList(element)).not.toContain('INV-2025-0007');
  });

  it('opens one invoice with its lines and the payments made against it, read only', async () => {
    const { fixture, http, element } = await loadFeesTab(setup());
    viewFirstInvoice(element);

    (await expectRequest(http, '/api/Parents/me/children/c-1/fees/invoices/i-1')).flush(
      json({ invoice: feesAli.invoices[0], lines: [{ code: 'TUITION', name: 'Tuition', amount: 1000, discount: 0, net: 1000 }], payments: feesAli.receipts }),
    );

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const text = element.textContent ?? '';
      expect(text).toContain('Invoice INV-2026-0001');
      expect(text).toContain('Tuition');
      expect(text).toContain('Payments against this invoice');
      expect(text).toContain('RCP-0001');
      expect(text).toContain('Cash');
    });
  });

  it('shows a refusal of the invoice detail as a message and no detail', async () => {
    const { fixture, http, element } = await loadFeesTab(setup());
    viewFirstInvoice(element);

    await refuseWith403(http, '/api/Parents/me/children/c-1/fees/invoices/i-1');

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const text = element.textContent ?? '';
      expect(text).toContain('The invoice could not be opened');
      expect(element.querySelector('#invoice-detail-heading')).toBeNull();
    });
  });

/** Clicks a button of the receipt row RCP-0001 whose text contains `label`. */
const clickReceiptButton = (element: HTMLElement, label: string) => {
  const row = [...element.querySelectorAll<HTMLElement>('[aria-label="Receipts"] li')].find((li) => li.textContent?.includes('RCP-0001'));
  [...row!.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes(label))?.click();
};

const receiptDetail = {
  id: 'r-1',
  number: 'RCP-0001',
  invoiceId: 'i-1',
  invoiceNumber: 'INV-2026-0001',
  campusId: 'p-1',
  amount: 400,
  method: 'Cash',
  receivedOn: '2026-04-10',
  reference: 'CASH-77',
  reversed: false,
};

describe('MyChildrenPage receipts', () => {
  it('downloads the receipt PDF from the receipt row', async () => {
    const { fixture, http, element } = await loadFeesTab(setup());
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
    vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:receipt');
    vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined);

    clickReceiptButton(element, 'Download receipt PDF');
    (await expectRequest(http, '/api/Parents/me/fee-receipts/r-1/pdf')).flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }));

    await vi.waitFor(() => {
      expect(click).toHaveBeenCalled();
    });
    fixture.detectChanges();
    expect(element.querySelector('[aria-label="Receipts"]')?.textContent ?? '').toContain('RCP-0001');
    click.mockRestore();
  });

  it('shows a refused receipt download as a message', async () => {
    const { fixture, http, element } = await loadFeesTab(setup());
    clickReceiptButton(element, 'Download receipt PDF');
    await refuseWith403(http, '/api/Parents/me/fee-receipts/r-1/pdf');

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent ?? '').toContain('The receipt could not be downloaded');
    });
  });

  it('opens one receipt read only with its number, invoice, amount, date, method and reference', async () => {
    const { fixture, http, element } = await loadFeesTab(setup());
    clickReceiptButton(element, 'View receipt');

    (await expectRequest(http, '/api/Parents/me/children/c-1/fees/receipts/r-1')).flush(json(receiptDetail));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const detail = receiptDetailText(element);
      expect(detail).toContain('Receipt RCP-0001');
      expect(detail).toContain('INV-2026-0001');
      expect(detail).toContain('400.00 PKR');
      expect(detail).toContain('Cash');
      expect(detail).toContain('CASH-77');
      expect(detail).toContain('Valid');
      expect(detail).not.toContain('Reversed');
    });
  });

  it('shows a reversed receipt as reversed', async () => {
    const { fixture, http, element } = await loadFeesTab(setup());
    clickReceiptButton(element, 'View receipt');

    (await expectRequest(http, '/api/Parents/me/children/c-1/fees/receipts/r-1')).flush(json({ ...receiptDetail, reference: null, reversed: true }));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const detail = receiptDetailText(element);
      expect(detail).toContain('Reversed');
      expect(detail).not.toContain('CASH-77');
    });
  });

  it('shows a refusal of the receipt detail as a message and no detail', async () => {
    const { fixture, http, element } = await loadFeesTab(setup());
    clickReceiptButton(element, 'View receipt');

    await refuseWith403(http, '/api/Parents/me/children/c-1/fees/receipts/r-1');

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent ?? '').toContain('The receipt could not be opened');
      expect(element.querySelector('#receipt-detail-heading')).toBeNull();
    });
  });
});

  it('hides the Fees tab and does not request fees when the Fees module is off', async () => {
    const { fixture, http, element } = setup(allTabModules.filter((m) => m !== ModuleCode.Fees));
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
    (await expectRequest(http, '/api/Parents/me/child-summaries')).flush(json(summaries));
    (await expectRequest(http, '/api/Parents/me/children/c-1/attendance')).flush(json(attendanceAli));
    (await expectRequest(http, '/api/Parents/me/children/c-1/homework')).flush(json(homeworkAli));

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      const labels = [...element.querySelectorAll<HTMLElement>('[role="tab"]')].map((t) => t.textContent ?? '');
      expect(labels.some((label) => label.includes('Fees'))).toBe(false);
      expect(labels.some((label) => label.includes('Attendance'))).toBe(true);
    });
    expect(http.match((request) => request.url.endsWith('/fees'))).toHaveLength(0);
  });

  it('downloads one published term as a report card PDF', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    await flushChildPage(http, [
      midTerm,
    ]);
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
    vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:report');
    vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => undefined);

    [...element.querySelectorAll<HTMLElement>('[role="tab"]')].find((el) => el.textContent?.includes('Report cards'))?.click();
    fixture.detectChanges();
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent ?? '').toContain('Mid Term');
    });

    [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Download report card PDF'))?.click();
    (await expectRequest(http, '/api/Parents/me/children/c-1/results/t-1/pdf')).flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }));

    await vi.waitFor(() => {
      expect(click).toHaveBeenCalled();
    });
    click.mockRestore();
  });

  it('shows the report card and the timetable of the selected child', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
    (await expectRequest(http, '/api/Parents/me/child-summaries')).flush(json(summaries));
    (await expectRequest(http, '/api/Parents/me/children/c-1/attendance')).flush(json([]));
    (await expectRequest(http, '/api/Parents/me/children/c-1/homework')).flush(json([]));
    (await expectRequest(http, '/api/Parents/me/children/c-1/results')).flush(
      json([
        {
          examTermId: 't-1',
          examTermName: 'Mid Term',
          academicYear: '2026-27',
          subjects: [{ subject: 'Math', obtained: 80, maximum: 100, passed: true }],
          total: 80,
          maximum: 100,
          percentage: 80,
        },
      ]),
    );
    (await expectRequest(http, '/api/Parents/me/children/c-1/timetable')).flush(
      json([
        {
          id: 's-1',
          courseId: 'k-1',
          courseName: 'Math',
          day: 'Monday',
          start: '09:00:00',
          end: '10:00:00',
          campusId: null,
          room: 'Room 2',
        },
      ]),
    );

    const openTab = (label: string) => {
      const tab = [...element.querySelectorAll<HTMLElement>('[role="tab"]')].find((el) => el.textContent?.includes(label));
      tab?.click();
      fixture.detectChanges();
    };

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      openTab('Report cards');
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent ?? '').toContain('Mid Term');
      expect(element.textContent ?? '').toContain('80%');
    });

    openTab('Timetable');
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent ?? '').toContain('Room 2');
      expect(element.textContent ?? '').toContain('09:00 to 10:00');
    });
  });

  it('sends a leave request for the selected child and lists it as waiting for the school', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    await flushChildPageEmpty(http);

    await openLeaveTab(fixture, element);
    submitLeaveForm(fixture, element, '2027-01-10', '2027-01-12', 'Family wedding');
    const post = await expectRequest(http, '/api/Parents/me/leave-requests');
    expect(post.request.method).toBe('POST');
    expect(JSON.parse(post.request.body as string)).toMatchObject({ studentId: 'c-1', reason: 'Family wedding' });
    post.flush(json('l-1'));

    (await expectRequest(http, '/api/Parents/me/children/c-1/leave-requests')).flush(
      json([{ id: 'l-1', startDate: '2027-01-10', endDate: '2027-01-12', reason: 'Family wedding', status: 'Pending' }]),
    );
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent ?? '').toContain('Family wedding');
      expect(element.textContent ?? '').toContain('Waiting for the school');
    });
  });

  it('shows the remark of a decided leave request and cancels a pending one', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    await flushChildPage(http, [], [
      { id: 'l-1', startDate: '2027-01-10', endDate: '2027-01-12', reason: 'Family wedding', status: 'Pending', decidedAt: null, decisionRemarks: null },
      { id: 'l-2', startDate: '2026-12-20', endDate: '2026-12-21', reason: 'Sick', status: 'Approved', decidedAt: '2026-12-19T08:00:00Z', decisionRemarks: 'Get well soon' },
    ]);
    await openLeaveTab(fixture, element);

    await waitForPage(fixture, async () => {
      expect(element.textContent ?? '').toContain('Remark: Get well soon');
    });

    const cancelButtons = [...element.querySelectorAll<HTMLButtonElement>('button')].filter((b) => b.textContent?.includes('Cancel request'));
    expect(cancelButtons).toHaveLength(1);
    cancelButtons[0].click();

    const post = await expectRequest(http, '/api/Parents/me/leave-requests/l-1/cancel');
    expect(post.request.method).toBe('POST');
    post.flush(null);
    (await expectRequest(http, '/api/Parents/me/children/c-1/leave-requests')).flush(
      json([{ id: 'l-1', startDate: '2027-01-10', endDate: '2027-01-12', reason: 'Family wedding', status: 'Cancelled', decidedAt: null, decisionRemarks: null }]),
    );
    await waitForPage(fixture, async () => {
      expect(element.textContent ?? '').toContain('Cancelled');
    });
  });

  it('lists the school notices sent to the parent on the Notices tab', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    await flushChildPageEmpty(http);
    (await expectRequest(http, '/api/Parents/me/notices')).flush(
      json([{ id: 'n-1', title: 'Sports day', body: 'Friday at nine', sentAt: '2026-12-23T08:00:00Z' }]),
    );

    const tab = [...element.querySelectorAll<HTMLElement>('[role="tab"]')].find((el) => el.textContent?.includes('Notices'));
    tab?.click();
    await waitForPage(fixture, async () => {
      expect(element.textContent ?? '').toContain('Sports day');
      expect(element.textContent ?? '').toContain('Friday at nine');
    });
  });

  it('does not send a leave request whose last day is before its first day', async () => {
    const { fixture, http, element } = setup();
    fixture.detectChanges();
    await flushChildPageEmpty(http);

    await openLeaveTab(fixture, element);
    submitLeaveForm(fixture, element, '2027-01-12', '2027-01-10', 'Family wedding');
    fixture.detectChanges();
    expect(element.textContent ?? '').toContain('The last day cannot be before the first day');
    expect(http.match((request) => request.method === 'POST')).toHaveLength(0);
  });

  it('hides the Attendance tab and does not request attendance when the Attendance module is off (EDP-65)', async () => {
    const { fixture, http, element } = setup(allTabModules.filter((m) => m !== ModuleCode.Attendance));
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
    (await expectRequest(http, '/api/Parents/me/child-summaries')).flush(json(summaries));
    (await expectRequest(http, '/api/Parents/me/children/c-1/homework')).flush(json(homeworkAli));
    (await expectRequest(http, '/api/Parents/me/children/c-1/fees')).flush(json(feesAli));

    await waitForPage(fixture, async () => {
      fixture.detectChanges();
      const labels = [...element.querySelectorAll<HTMLElement>('[role="tab"]')].map((t) => t.textContent ?? '');
      expect(labels.some((label) => label.includes('Attendance'))).toBe(false);
      expect(labels.some((label) => label.includes('Homework'))).toBe(true);
    });
    expect(http.match((request) => request.url.endsWith('/attendance'))).toHaveLength(0);
  });

  it("shows the child's route, stop and pickup time on the transport tab when the module is on", async () => {
    const { fixture, http, element } = setup([ModuleCode.Students, ModuleCode.Transport]);
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
    (await expectRequest(http, '/api/Parents/me/child-summaries')).flush(json(summaries));
    (await expectRequest(http, '/api/Parents/me/children/c-1/transport')).flush(
      json([{ routeName: 'North line', stopName: 'Model Town', pickupTime: '07:30:00', plateNumber: 'ABC-1' }]),
    );

    await waitForText(fixture, element, 'North line');
    expect(element.textContent).toContain('Model Town');
    expect(element.textContent).toContain('07:30');
    expect(element.textContent).toContain('ABC-1');
  });

  it("shows the child's room and out-passes on the hostel tab when the module is on", async () => {
    const { fixture, http, element } = setup([ModuleCode.Students, ModuleCode.Hostel]);
    fixture.detectChanges();
    (await expectRequest(http, '/api/Parents/me/children')).flush(json(children));
    (await expectRequest(http, '/api/Parents/me/child-summaries')).flush(json(summaries));
    (await expectRequest(http, '/api/Parents/me/children/c-1/hostel')).flush(
      json({ buildingName: 'North House', roomNumber: 'N-12', outPasses: [{ outAt: '2026-12-26T08:00:00Z', expectedReturnAt: '2026-12-26T18:00:00Z', status: 'Authorized' }] }),
    );

    await waitForText(fixture, element, 'North House');
    expect(element.textContent).toContain('N-12');
    expect(element.textContent).toContain('Out on pass');
  });
});
