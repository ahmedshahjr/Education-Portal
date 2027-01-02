import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { percentageText } from '../../shared/exams/exam-result-labels';
import { MyHomeworkDto, MySectionAttendanceDto, MyTermResultDto, StudentPortalClient } from '../../web-api-client';

/** How many homework items the dashboard lists. */
const UPCOMING_HOMEWORK_LIMIT = 5;

/**
 * The student's summary on My day (EDP-64): the next homework due, attendance per section and the published results. Each card
 * is shown only when the server answers for it, so a module that is off for the school (LMS, Attendance, Exams) hides its card
 * instead of failing the page. Read only.
 */
@Component({
  selector: 'app-student-dashboard',
  imports: [LocalDatePipe, LoadingStateComponent, MatCardModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-dashboard.component.html',
  styleUrl: './student-dashboard.component.css',
})
export class StudentDashboardComponent {
  private readonly studentPortal = inject(StudentPortalClient);

  /** Null when the card is not available: the source failed or the module is off. Undefined while it loads. */
  protected readonly homework = signal<MyHomeworkDto[] | null | undefined>(undefined);
  protected readonly attendance = signal<MySectionAttendanceDto[] | null | undefined>(undefined);
  protected readonly percentageText = percentageText;
  protected readonly results = signal<MyTermResultDto[] | null | undefined>(undefined);
  protected readonly loading = computed(() => this.homework() === undefined && this.attendance() === undefined && this.results() === undefined);

  /** Homework not yet past its due time, earliest due first. Null when the card is not available. */
  protected readonly upcomingHomework = computed(() => {
    const items = this.homework();
    if (!items) return null;
    return items
      .filter((item) => item.dueAt.getTime() >= Date.now())
      .sort((a, b) => a.dueAt.getTime() - b.dueAt.getTime())
      .slice(0, UPCOMING_HOMEWORK_LIMIT);
  });

  constructor() {
    this.studentPortal.getMyHomework().subscribe({
      next: (items) => this.homework.set(items),
      error: () => this.homework.set(null),
    });
    this.studentPortal.getMyAttendance().subscribe({
      next: (items) => this.attendance.set(items),
      error: () => this.attendance.set(null),
    });
    this.studentPortal.getMyPublishedResults(undefined, undefined).subscribe({
      next: (items) => this.results.set(items),
      error: () => this.results.set(null),
    });
  }

  /** The server sends null, not a missing field, when a section has no percentage (for example only excused marks). */
  protected percentage(value: number | null | undefined): string {
    return value == null ? '—' : `${value}%`;
  }
}
