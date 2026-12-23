import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTabsModule } from '@angular/material/tabs';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { MODULE_CODES, ModulesService } from '../../core/modules/modules.service';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { invoiceStatusLabel } from '../fees/fee-invoices.logic';
import {
  FeeInvoiceDto,
  MyChildFeesDto,
  MyChildLeaveRequestDto,
  MyCourseAttendanceDto,
  MyHomeworkDto,
  MyTermResultDto,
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
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    ReactiveFormsModule,
    MatTabsModule,
    PageHeaderComponent,
    LoadingStateComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-children.page.html',
  styleUrl: './my-children.page.css',
})
export class MyChildrenPage {
  private readonly parents = inject(ParentsClient);
  private readonly modules = inject(ModulesService);

  /** The Fees tab and its request are shown only when the Fees module is on for the school (the server refuses it otherwise, SEC-AUTHZ-01). */
  protected readonly feesEnabled = computed(() => this.modules.isEnabled(MODULE_CODES.fees));

  protected readonly children = signal<readonly UserDetailsDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly selectedId = signal<string | null>(null);
  protected readonly attendance = signal<readonly MyCourseAttendanceDto[] | null>(null);
  protected readonly attendanceError = signal<string | null>(null);
  protected readonly homework = signal<readonly MyHomeworkDto[] | null>(null);
  protected readonly homeworkError = signal<string | null>(null);
  protected readonly results = signal<readonly MyTermResultDto[] | null>(null);
  protected readonly resultsError = signal<string | null>(null);
  protected readonly timetable = signal<readonly TimetableSlotDto[] | null>(null);
  protected readonly timetableError = signal<string | null>(null);
  protected readonly fees = signal<MyChildFeesDto | null>(null);
  protected readonly feesError = signal<string | null>(null);
  protected readonly pdfError = signal<string | null>(null);
  protected readonly leaves = signal<readonly MyChildLeaveRequestDto[] | null>(null);
  protected readonly leavesError = signal<string | null>(null);
  protected readonly leaveSaveError = signal<string | null>(null);
  protected readonly leaveSent = signal(false);
  protected readonly leaveSaving = signal(false);

  /** Client mirror of the server's rules for a leave request (EDP-65): both days, the last not before the first, a reason of at most 500 characters. */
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
    this.parents.getMyChildren().subscribe({
      next: (children) => {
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
    this.pdfError.set(null);
    this.results.set(null);
    this.resultsError.set(null);
    this.timetable.set(null);
    this.timetableError.set(null);
    this.leaves.set(null);
    this.leavesError.set(null);
    this.leaveSent.set(false);
    this.leaveSaveError.set(null);
    this.leaveForm.reset();

    this.loadLeaves(childId);
    if (this.feesEnabled()) {
      this.parents.getMyChildFees(childId).subscribe({
        next: (fees) => this.ifSelected(childId, () => this.fees.set(fees)),
        error: (error: unknown) => this.ifSelected(childId, () => this.feesError.set(problemMessages(error)[0])),
      });
    }
    this.parents.getMyChildAttendance(childId).subscribe({
      next: (rows) => this.ifSelected(childId, () => this.attendance.set(rows)),
      error: (error: unknown) => this.ifSelected(childId, () => this.attendanceError.set(problemMessages(error)[0])),
    });
    this.parents.getMyChildHomework(childId).subscribe({
      next: (rows) => this.ifSelected(childId, () => this.homework.set(rows)),
      error: (error: unknown) => this.ifSelected(childId, () => this.homeworkError.set(problemMessages(error)[0])),
    });
    this.parents.getMyChildResults(childId).subscribe({
      next: (rows) => this.ifSelected(childId, () => this.results.set(rows)),
      error: (error: unknown) => this.ifSelected(childId, () => this.resultsError.set(problemMessages(error)[0])),
    });
    this.parents.getMyChildTimetable(childId, undefined).subscribe({
      next: (rows) => this.ifSelected(childId, () => this.timetable.set(rows)),
      error: (error: unknown) => this.ifSelected(childId, () => this.timetableError.set(problemMessages(error)[0])),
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

  protected leaveStatusLabel(status: string): string {
    switch (status) {
      case 'Approved':
        return $localize`:@@myChildren.leaveStatusApproved:Approved`;
      case 'Rejected':
        return $localize`:@@myChildren.leaveStatusRejected:Rejected`;
      default:
        return $localize`:@@myChildren.leaveStatusPending:Waiting for the school`;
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

  protected statusLabel(invoice: FeeInvoiceDto): string {
    return invoiceStatusLabel(invoice.status);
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
