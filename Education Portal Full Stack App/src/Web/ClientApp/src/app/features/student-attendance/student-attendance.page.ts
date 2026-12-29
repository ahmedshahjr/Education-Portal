import { formatDate } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, LOCALE_ID, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { MyAttendanceDayDto, MyAttendanceMonthDto, StudentPortalClient } from '../../web-api-client';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { attendanceStatusLabel, buildCalendarCells, CalendarCell } from './student-attendance.logic';

/**
 * The signed-in student's own attendance for one month (EDP-64): a calendar of the month, the days in a list, and the
 * month's attendance percentage. The server returns only the student's own marks from the saved daily registers. Read only.
 */
@Component({
  selector: 'app-student-attendance-page',
  imports: [
    MatTableModule,
    CalendarDatePipe,
    MatButtonModule,
    MatCardModule,
    AppIconComponent,
    PageHeaderComponent,
    LoadingStateComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-attendance.page.html',
  styleUrl: './student-attendance.page.css',
})
export class StudentAttendancePage {
  private readonly studentPortal = inject(StudentPortalClient);
  private readonly locale = inject(LOCALE_ID);

  /** The first day of the month on screen. */
  protected readonly monthStart = signal(startOfThisMonth());
  protected readonly month = signal<MyAttendanceMonthDto | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly monthTitle = computed(() => formatDate(this.monthStart(), 'MMMM y', this.locale));
  protected readonly weekdays = computed(() => weekdayNames(this.locale));
  protected readonly cells = computed<readonly CalendarCell[]>(() => buildCalendarCells(this.monthStart(), this.month()?.days ?? []));
  protected readonly weeks = computed<readonly (readonly CalendarCell[])[]>(() => chunk(this.cells(), 7));
  protected readonly days = computed<readonly MyAttendanceDayDto[]>(() => this.month()?.days ?? []);
  protected readonly isCurrentMonth = computed(() => dateKey(this.monthStart()) === dateKey(startOfThisMonth()));

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    const start = this.monthStart();
    this.studentPortal.getMyAttendanceMonth(start.getFullYear(), start.getMonth() + 1).subscribe({
      next: (month) => this.month.set(month),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected showMonth(offset: number): void {
    const start = this.monthStart();
    this.monthStart.set(new Date(start.getFullYear(), start.getMonth() + offset, 1));
    this.month.set(null);
    this.load();
  }

  protected localDate(value: Date): Date {
    return fromApiDate(value);
  }

  protected statusLabel(status: MyAttendanceDayDto['status']): string {
    return attendanceStatusLabel(status);
  }

  protected percentage(value: number | null | undefined): string {
    return value === null || value === undefined ? '—' : `${value}%`;
  }
}

/** Splits the calendar squares into weeks of seven. */
function chunk(cells: readonly CalendarCell[], size: number): CalendarCell[][] {
  const weeks: CalendarCell[][] = [];
  for (let i = 0; i < cells.length; i += size) {
    weeks.push(cells.slice(i, i + size));
  }
  return weeks;
}

function startOfThisMonth(): Date {
  const now = new Date();
  return new Date(now.getFullYear(), now.getMonth(), 1);
}

/** Short weekday names, Monday first, in the screen's language. 1 January 2024 was a Monday. */
function weekdayNames(locale: string): string[] {
  return [1, 2, 3, 4, 5, 6, 7].map((day) => formatDate(new Date(2024, 0, day), 'EEE', locale));
}
