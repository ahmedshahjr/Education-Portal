import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTabsModule } from '@angular/material/tabs';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { invoiceStatusLabel } from '../fees/fee-invoices.logic';
import {
  FeeInvoiceDto,
  MyChildFeesDto,
  MyCourseAttendanceDto,
  MyHomeworkDto,
  MyTermResultDto,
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
    MatSelectModule,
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

    this.parents.getMyChildFees(childId).subscribe({
      next: (fees) => this.ifSelected(childId, () => this.fees.set(fees)),
      error: (error: unknown) => this.ifSelected(childId, () => this.feesError.set(problemMessages(error)[0])),
    });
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
