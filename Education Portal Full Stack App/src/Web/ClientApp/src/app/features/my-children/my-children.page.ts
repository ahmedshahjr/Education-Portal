import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTabsModule } from '@angular/material/tabs';
import { catchError, forkJoin, of } from 'rxjs';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { fromPickerDate, pickerControl, pickerErrorState, toPickerDate } from '../../shared/date/picker-date';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { gradeText, overallResult, percentageText, subjectMarks } from '../../shared/exams/exam-result-labels';
import { saveDownload } from '../../shared/files/save-file';
import { MODULE_CODES, ModulesService } from '../../core/modules/modules.service';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { HouseholdHeaderComponent } from '../../shared/components/household-header/household-header.component';
import { classLevelLabel } from '../school-page/school-page.labels';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import {
  FeeInvoiceDto,
  FeeInvoiceStatus,
  FeeReceiptDto,
  MyChildFeeInvoiceDto,
  MyChildFeesDto,
  PaymentMethod,
  MyChildLeaveRequestDto,
  MyNoticeDto,
  MySectionAttendanceDto,
  ChildHomeworkDto,
  HomeworkCompletion,
  MyTermResultDto,
  ClassLevel,
  MyChildSummaryDto,
  MyChildHostelDto,
  OutPassStatus,
  MyChildTransportDto,
  ApplyStudentLeaveCommand,
  ParentsClient,
  TimetableSlotDto,
  UserDetailsDto,
} from '../../web-api-client';

/**
 * A parent's own portal (EDP-65): a child switcher, then the selected child's attendance and homework. Every child is read
 * from the server, which refuses a child not linked to the parent, so this page only chooses which linked child to show.
 */
@Component({
  selector: 'app-my-children-page',
  imports: [
    CalendarDatePipe,
    DecimalPipe,
    LocalDatePipe,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    ReactiveFormsModule,
    MatTabsModule,
    PageHeaderComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    HouseholdHeaderComponent,
  ],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-children.page.html',
  styleUrl: './my-children.page.css',
})
export class MyChildrenPage {
  private readonly parents = inject(ParentsClient);
  private readonly modules = inject(ModulesService);

  /** The selected child's notice flags (split custody, EDP-19). Unknown means shown: the server still refuses what the link does not allow. */
  private readonly academicNotices = computed(() => this.selectedSummary()?.receivesAcademicNotices ?? true);
  private readonly financialNotices = computed(() => this.selectedSummary()?.receivesFinancialNotices ?? true);
  /** Leave requests need the module and academic notices. */
  protected readonly leaveEnabled = computed(() => this.communicationEnabled() && this.academicNotices());
  /** The Fees tab and its request are shown only when the Fees module is on for the school (the server refuses it otherwise, SEC-AUTHZ-01). */
  protected readonly feesEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.fees) && this.financialNotices());
  /** Each tab and its request is shown only when its module is on for the school (EDP-65, graceful per-tab gating). */
  protected readonly attendanceEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.attendance) && this.academicNotices());
  protected readonly resultsEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.exams) && this.academicNotices());
  protected readonly hostelEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.hostel) && this.academicNotices());
  protected readonly transportEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.transport) && this.academicNotices());
  protected readonly timetableEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.timetable) && this.academicNotices());
  protected readonly homeworkEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.lms) && this.academicNotices());
  protected readonly communicationEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.parentCommunication));

  protected readonly children = signal<readonly UserDetailsDto[] | null>(null);
  /** The household header (EDP-65): each linked child's class level and first campus, from the server. */
  protected readonly summaries = signal<readonly MyChildSummaryDto[] | null>(null);
  protected readonly selectedSummary = computed(() => this.summaries()?.find((child) => child.id === this.selectedId()) ?? null);
  /** The household header's class level. The API sends the enum name (for example Class1) for a nullable enum, which the generated client types as a class, so it is read as the enum here. */
  protected levelLabel(level: unknown): string {
    return classLevelLabel(level as ClassLevel);
  }
  protected readonly loadError = signal<string | null>(null);

  protected readonly selectedId = signal<string | null>(null);
  protected readonly attendance = signal<readonly MySectionAttendanceDto[] | null>(null);
  protected readonly attendanceError = signal<string | null>(null);
  protected readonly homework = signal<readonly ChildHomeworkDto[] | null>(null);
  protected readonly homeworkError = signal<string | null>(null);
  protected readonly subjectMarks = subjectMarks;
  protected readonly overallResult = overallResult;
  protected readonly percentageText = percentageText;
  protected readonly gradeText = gradeText;
  protected readonly results = signal<readonly MyTermResultDto[] | null>(null);
  protected readonly resultsError = signal<string | null>(null);
  /** The last download of a report card or a homework file that failed or had nothing to save. */
  protected readonly downloadError = signal<string | null>(null);
  protected readonly timetable = signal<readonly TimetableSlotDto[] | null>(null);
  protected readonly timetableError = signal<string | null>(null);
  protected readonly transport = signal<readonly MyChildTransportDto[] | null>(null);
  protected readonly transportError = signal<string | null>(null);
  protected readonly hostel = signal<MyChildHostelDto | null>(null);
  protected readonly hostelError = signal<string | null>(null);
  protected readonly fees = signal<MyChildFeesDto | null>(null);
  protected readonly feesError = signal<string | null>(null);
  /** Client-side filters over the loaded invoices (EDP-66). They only narrow what the server returned; the server stays the authority. */
  protected readonly academicYearFilter = signal('');
  protected readonly statusFilter = signal<'all' | 'open' | 'paid'>('all');
  protected readonly academicYears = computed(() =>
    [...new Set((this.fees()?.invoices ?? []).map((invoice) => invoice.academicYear))].sort((a, b) => a.localeCompare(b)),
  );
  protected readonly filteredInvoices = computed(() => {
    const invoices = this.fees()?.invoices ?? [];
    const year = this.academicYearFilter();
    const status = this.statusFilter();
    return invoices.filter((invoice) => {
      if (year && invoice.academicYear !== year) {
        return false;
      }
      if (status === 'open') {
        return invoice.status !== FeeInvoiceStatus.Paid;
      }
      if (status === 'paid') {
        return invoice.status === FeeInvoiceStatus.Paid;
      }
      return true;
    });
  });
  /** The invoice opened in the detail panel: its lines and payments, read only (EDP-66). */
  protected readonly selectedInvoice = signal<MyChildFeeInvoiceDto | null>(null);
  protected readonly invoiceError = signal<string | null>(null);
  protected readonly pdfError = signal<string | null>(null);
  /** The receipt opened in the read-only detail panel (EDP-66). */
  protected readonly selectedReceipt = signal<FeeReceiptDto | null>(null);
  protected readonly receiptError = signal<string | null>(null);
  protected readonly receiptPdfError = signal<string | null>(null);
  protected readonly leaves = signal<readonly MyChildLeaveRequestDto[] | null>(null);
  protected readonly leavesError = signal<string | null>(null);
  /** School notices sent to the signed-in parent (EDP-65). They are not per child, so they load once with the page. */
  protected readonly notices = signal<readonly MyNoticeDto[] | null>(null);
  protected readonly noticesError = signal<string | null>(null);
  protected readonly leaveSaveError = signal<string | null>(null);
  protected readonly leaveSent = signal(false);
  protected readonly leaveSaving = signal(false);

  /** Client mirror of the server's rules for a leave request (EDP-65): both days, the last not before the first, a reason of at most 500 characters. */
  protected readonly toPickerDate = toPickerDate;
  protected readonly fromPickerDate = fromPickerDate;
  protected readonly pickerErrorState = pickerErrorState;
  protected readonly pickerControl = pickerControl;
  protected readonly leaveForm = inject(FormBuilder).nonNullable.group({
    startDate: ['', Validators.required],
    endDate: ['', [Validators.required, notBeforeStart]],
    reason: ['', [Validators.required, Validators.maxLength(500)]],
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    if (this.communicationEnabled()) {
      this.loadNotices();
    }
    // The summaries carry each child's notice flags, so the first child is selected only once both have answered.
    forkJoin({
      summaries: this.parents.getMyChildSummaries().pipe(catchError(() => of([]))),
      children: this.parents.getMyChildren(),
    }).subscribe({
      next: ({ summaries, children }) => {
        this.summaries.set(summaries);
        this.children.set(children);
        if (children.length > 0 && this.selectedId() === null) {
          this.select(children[0].id);
        }
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Shows one child. Anything still loading for the previous child is cleared, and a late reply for it is ignored. */
  protected select(childId: string): void {
    this.selectedId.set(childId);
    this.attendance.set(null);
    this.attendanceError.set(null);
    this.homework.set(null);
    this.homeworkError.set(null);
    this.fees.set(null);
    this.feesError.set(null);
    this.academicYearFilter.set('');
    this.statusFilter.set('all');
    this.selectedInvoice.set(null);
    this.invoiceError.set(null);
    this.pdfError.set(null);
    this.selectedReceipt.set(null);
    this.receiptError.set(null);
    this.receiptPdfError.set(null);
    this.results.set(null);
    this.resultsError.set(null);
    this.timetable.set(null);
    this.timetableError.set(null);
    this.transport.set(null);
    this.transportError.set(null);
    this.hostel.set(null);
    this.hostelError.set(null);
    this.leaves.set(null);
    this.leavesError.set(null);
    this.leaveSent.set(false);
    this.leaveSaveError.set(null);
    this.leaveForm.reset();

    if (this.leaveEnabled()) {
      this.loadLeaves(childId);
    }
    if (this.feesEnabled()) {
      this.parents.getMyChildFees(childId).subscribe({
        next: (fees) => this.ifSelected(childId, () => this.fees.set(fees)),
        error: (error: unknown) => this.ifSelected(childId, () => this.feesError.set(problemMessages(error)[0])),
      });
    }
    if (this.attendanceEnabled()) {
      this.parents.getMyChildAttendance(childId).subscribe({
        next: (rows) => this.ifSelected(childId, () => this.attendance.set(rows)),
        error: (error: unknown) => this.ifSelected(childId, () => this.attendanceError.set(problemMessages(error)[0])),
      });
    }
    if (this.homeworkEnabled()) {
      this.parents.getMyChildHomework(childId).subscribe({
        next: (rows) => this.ifSelected(childId, () => this.homework.set(rows)),
        error: (error: unknown) => this.ifSelected(childId, () => this.homeworkError.set(problemMessages(error)[0])),
      });
    }
    if (this.resultsEnabled()) {
      this.parents.getMyChildResults(childId).subscribe({
        next: (rows) => this.ifSelected(childId, () => this.results.set(rows)),
        error: (error: unknown) => this.ifSelected(childId, () => this.resultsError.set(problemMessages(error)[0])),
      });
    }
    if (this.hostelEnabled()) {
      this.parents.getMyChildHostel(childId).subscribe({
        next: (hostel) => this.ifSelected(childId, () => this.hostel.set(hostel)),
        error: (error: unknown) => this.ifSelected(childId, () => this.hostelError.set(problemMessages(error)[0])),
      });
    }
    if (this.transportEnabled()) {
      this.parents.getMyChildTransport(childId).subscribe({
        next: (rows) => this.ifSelected(childId, () => this.transport.set(rows)),
        error: (error: unknown) => this.ifSelected(childId, () => this.transportError.set(problemMessages(error)[0])),
      });
    }
    if (this.timetableEnabled()) {
      this.parents.getMyChildTimetable(childId, undefined).subscribe({
        next: (rows) => this.ifSelected(childId, () => this.timetable.set(rows)),
        error: (error: unknown) => this.ifSelected(childId, () => this.timetableError.set(problemMessages(error)[0])),
      });
    }
  }

  private loadNotices(): void {
    this.noticesError.set(null);
    this.parents.getMyNotices().subscribe({
      next: (rows) => this.notices.set(rows),
      error: (error: unknown) => this.noticesError.set(problemMessages(error)[0]),
    });
  }

  private loadLeaves(childId: string): void {
    this.parents.getMyChildLeaveRequests(childId).subscribe({
      next: (rows) => this.ifSelected(childId, () => this.leaves.set(rows)),
      error: (error: unknown) => this.ifSelected(childId, () => this.leavesError.set(problemMessages(error)[0])),
    });
  }

  /** Sends a leave request for the selected child, then lists the requests again. The server checks the link and the module. */
  protected sendLeave(childId: string): void {
    if (this.leaveForm.invalid || this.leaveSaving()) {
      this.leaveForm.markAllAsTouched();
      return;
    }
    const value = this.leaveForm.getRawValue();
    this.leaveSaving.set(true);
    this.leaveSaveError.set(null);
    this.leaveSent.set(false);
    this.parents
      .applyStudentLeave(
        new ApplyStudentLeaveCommand({
          studentId: childId,
          startDate: dayOf(value.startDate),
          endDate: dayOf(value.endDate),
          reason: value.reason,
        }),
      )
      .subscribe({
        next: () => {
          this.leaveSaving.set(false);
          this.leaveForm.reset();
          this.leaveSent.set(true);
          this.loadLeaves(childId);
        },
        error: (error: unknown) => {
          this.leaveSaving.set(false);
          this.leaveSaveError.set(problemMessages(error)[0]);
        },
      });
  }

  /** Only a pending request can be withdrawn; the server refuses a decided one (EDP-65). */
  protected canCancelLeave(row: MyChildLeaveRequestDto): boolean {
    return row.status === 'Pending';
  }

  /** Withdraws a pending leave request of the selected child, then lists the requests again. */
  protected cancelLeave(row: MyChildLeaveRequestDto, childId: string): void {
    this.leaveSaveError.set(null);
    this.parents.cancelStudentLeave(row.id).subscribe({
      next: () => this.loadLeaves(childId),
      error: (error: unknown) => this.leaveSaveError.set(problemMessages(error)[0]),
    });
  }

  protected leaveStatusLabel(status: string): string {
    switch (status) {
      case 'Approved':
        return $localize`:@@myChildren.leaveStatusApproved:Approved`;
      case 'Rejected':
        return $localize`:@@myChildren.leaveStatusRejected:Rejected`;
      case 'Cancelled':
        return $localize`:@@myChildren.leaveStatusCancelled:Cancelled`;
      default:
        return $localize`:@@myChildren.leaveStatusPending:Waiting for the school`;
    }
  }

  protected outPassLabel(status: OutPassStatus): string {
    switch (status) {
      case OutPassStatus.Authorized:
        return $localize`:@@myChildren.outPassAuthorized:Out on pass`;
      case OutPassStatus.Returned:
        return $localize`:@@myChildren.outPassReturned:Returned`;
      default:
        return $localize`:@@myChildren.outPassRequested:Waiting for the warden`;
    }
  }

  protected fullName(child: UserDetailsDto): string {
    return `${child.firstName}${child.middleName ? ' ' + child.middleName : ''} ${child.lastName}`;
  }

  /** Clock time without seconds, from the API's "HH:mm:ss". */
  protected clock(value: string): string {
    return value.slice(0, 5);
  }

  protected percentage(value: number | undefined): string {
    return value === undefined || value === null ? '-' : `${Math.round(value)}%`;
  }

  /** The status as the parent reads it: an invoice with nothing paid yet is "Unpaid" (EDP-66). */
  protected statusLabel(invoice: FeeInvoiceDto): string {
    switch (invoice.status) {
      case FeeInvoiceStatus.Issued:
        return $localize`:@@myChildren.statusUnpaid:Unpaid`;
      case FeeInvoiceStatus.PartiallyPaid:
        return $localize`:@@myChildren.statusPartiallyPaid:Partly paid`;
      case FeeInvoiceStatus.Paid:
        return $localize`:@@myChildren.statusPaid:Paid`;
      case FeeInvoiceStatus.Overdue:
        return $localize`:@@myChildren.statusOverdue:Overdue`;
      default:
        return String(invoice.status);
    }
  }

  protected statusClass(invoice: FeeInvoiceDto): string {
    return `mm-my-children__badge mm-my-children__badge--${String(invoice.status).toLowerCase()}`;
  }

  /** The payment method as the parent reads it on a receipt (EDP-66). */
  protected methodLabel(method: PaymentMethod): string {
    switch (method) {
      case PaymentMethod.Cash:
        return $localize`:@@myChildren.methodCash:Cash`;
      case PaymentMethod.BankTransfer:
        return $localize`:@@myChildren.methodBank:Bank transfer`;
      case PaymentMethod.Cheque:
        return $localize`:@@myChildren.methodCheque:Cheque`;
      case PaymentMethod.MobileWallet:
        return $localize`:@@myChildren.methodWallet:Mobile wallet`;
      default:
        return String(method);
    }
  }

  /** Opens one invoice's lines and payments for the selected child. A late reply for another child is ignored. */
  protected openInvoice(childId: string, invoice: FeeInvoiceDto): void {
    this.invoiceError.set(null);
    this.selectedInvoice.set(null);
    this.parents.getMyChildFeeInvoice(childId, invoice.id).subscribe({
      next: (detail) => this.ifSelected(childId, () => this.selectedInvoice.set(detail)),
      error: (error: unknown) => this.ifSelected(childId, () => this.invoiceError.set(problemMessages(error)[0])),
    });
  }

  protected closeInvoice(): void {
    this.selectedInvoice.set(null);
    this.invoiceError.set(null);
  }

  /** Downloads one of the selected child's invoices. The server refuses an invoice of a child whose fees are not linked to the parent. */
  protected downloadInvoice(invoice: FeeInvoiceDto): void {
    this.pdfError.set(null);
    this.parents.getMyChildFeeInvoicePdf(invoice.id).subscribe({
      next: (file) => {
        const url = URL.createObjectURL(file.data);
        const link = document.createElement('a');
        link.href = url;
        link.download = `${invoice.number}.pdf`;
        link.click();
        URL.revokeObjectURL(url);
      },
      error: (error: unknown) => this.pdfError.set(problemMessages(error)[0]),
    });
  }

  /** Downloads one receipt of the selected child as a PDF. The server refuses a receipt of a child not linked to the parent. */
  /** Downloads one published term of the selected child as a report card PDF (EDP-65). */
  protected downloadResult(term: MyTermResultDto): void {
    const childId = this.selectedId();
    if (!childId) {
      return;
    }
    this.downloadError.set(null);
    saveDownload(
      document,
      this.parents.getMyChildResultPdf(childId, term.examTermId),
      `report-card-${term.examTermName}.pdf`,
      (error: unknown) => this.downloadError.set(problemMessages(error)[0]),
    );
  }

  /** The teacher's verdict on the child's work (EDP-61), or "Not marked yet" until the teacher records one. */
  protected homeworkVerdictLabel(item: ChildHomeworkDto): string {
    const verdict = item.completion as unknown as HomeworkCompletion | undefined;
    if (verdict === HomeworkCompletion.Completed) return $localize`:@@homework.completionCompleted:Completed`;
    if (verdict === HomeworkCompletion.Incomplete) return $localize`:@@homework.completionIncomplete:Incomplete`;
    if (verdict === HomeworkCompletion.Missing) return $localize`:@@homework.completionMissing:Missing`;
    return $localize`:@@myChildren.homeworkNotMarked:Not marked yet`;
  }

  /** Downloads the newest file the selected child uploaded for a homework (EDP-64). The server refuses a child not linked to the parent. */
  protected downloadHomeworkFile(item: ChildHomeworkDto): void {
    const childId = this.selectedId();
    if (!childId) {
      return;
    }
    this.downloadError.set(null);
    this.parents.getMyChildHomeworkFiles(childId, item.id).subscribe({
      next: (files) => {
        const newest = files[files.length - 1];
        if (!newest) {
          this.downloadError.set($localize`:@@myChildren.homeworkFileEmpty:No file has been uploaded for this homework.`);
          return;
        }
        saveDownload(
          document,
          this.parents.getMyChildHomeworkFile(childId, item.id, newest.id),
          newest.fileName,
          (error: unknown) => this.downloadError.set(problemMessages(error)[0]),
        );
      },
      error: (error: unknown) => this.downloadError.set(problemMessages(error)[0]),
    });
  }

  protected downloadReceipt(receipt: FeeReceiptDto): void {
    this.receiptPdfError.set(null);
    this.parents.getMyChildFeeReceiptPdf(receipt.id).subscribe({
      next: (file) => {
        const url = URL.createObjectURL(file.data);
        const link = document.createElement('a');
        link.href = url;
        link.download = `${receipt.number}.pdf`;
        link.click();
        URL.revokeObjectURL(url);
      },
      error: (error: unknown) => this.receiptPdfError.set(problemMessages(error)[0]),
    });
  }

  /** Opens one receipt for the selected child, read only. A late reply for another child is ignored. */
  protected openReceipt(childId: string, receipt: FeeReceiptDto): void {
    this.receiptError.set(null);
    this.selectedReceipt.set(null);
    this.parents.getMyChildFeeReceipt(childId, receipt.id).subscribe({
      next: (detail) => this.ifSelected(childId, () => this.selectedReceipt.set(detail)),
      error: (error: unknown) => this.ifSelected(childId, () => this.receiptError.set(problemMessages(error)[0])),
    });
  }

  protected closeReceipt(): void {
    this.selectedReceipt.set(null);
    this.receiptError.set(null);
  }

  /** The receipt status as the parent reads it: a reversed receipt says so (EDP-66). */
  protected receiptStatusLabel(receipt: FeeReceiptDto): string {
    return receipt.reversed
      ? $localize`:@@myChildren.receiptReversed:Reversed`
      : $localize`:@@myChildren.receiptValid:Valid`;
  }

  private ifSelected(childId: string, apply: () => void): void {
    if (this.selectedId() === childId) {
      apply();
    }
  }
}

/** A `yyyy-MM-dd` value from a date input, as local midnight: the generated client sends it back as the same calendar day. */
function dayOf(value: string): Date {
  const [year, month, day] = value.split('-').map(Number);
  return new Date(year, month - 1, day);
}

/** The last day must not be before the first day (the server rule ApplyStudentLeaveCommandValidator). */
function notBeforeStart(control: AbstractControl): ValidationErrors | null {
  const start = control.parent?.get('startDate')?.value;
  const end = control.value;
  return start && end && end < start ? { notBeforeStart: true } : null;
}
