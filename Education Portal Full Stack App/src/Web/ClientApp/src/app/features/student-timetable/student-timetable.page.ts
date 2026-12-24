import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { forkJoin } from 'rxjs';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { dateKey } from '../academic-calendar/academic-calendar.logic';
import { StudentLessonDto, StudentPortalClient } from '../../web-api-client';
import { StudentTimetableApi } from './student-timetable.api';

/** One day of the school week (Monday to Sunday) with the student's lessons on it. */
export interface WeekDay {
  readonly date: Date;
  readonly lessons: readonly StudentLessonDto[];
}

/**
 * The student's own lessons for today (EDP-64), read from the my-day endpoint. The server returns only the classes the student
 * is enrolled in, so the screen does not filter by student.
 */
@Component({
  selector: 'app-student-timetable-page',
  imports: [LocalDatePipe, MatCardModule, PageHeaderComponent, LoadingStateComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-timetable.page.html',
  styleUrl: './student-timetable.page.css',
})
export class StudentTimetablePage {
  private readonly studentPortal = inject(StudentPortalClient);
  private readonly timetable = inject(StudentTimetableApi);

  protected readonly lessons = signal<readonly StudentLessonDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  /** The Monday to Sunday week that holds today, each day with its lessons (EDP-64). */
  protected readonly week = signal<readonly WeekDay[] | null>(null);
  protected readonly weekError = signal<string | null>(null);

  constructor() {
    this.load();
    this.loadWeek();
  }

  /** Loads the seven days of this week. Each day is read from the server, which answers only the student's own classes. */
  protected loadWeek(): void {
    this.weekError.set(null);
    const today = new Date();
    const offset = (today.getDay() + 6) % 7;
    const days = Array.from({ length: 7 }, (_, index) => new Date(today.getFullYear(), today.getMonth(), today.getDate() - offset + index));
    forkJoin(days.map((day) => this.timetable.listLessons(dateKey(day)))).subscribe({
      next: (lessons) => this.week.set(days.map((date, index) => ({ date, lessons: lessons[index] }))),
      error: (error: unknown) => this.weekError.set(problemMessages(error)[0]),
    });
  }

  protected load(): void {
    this.loadError.set(null);
    this.studentPortal.getMyStudentDay(undefined).subscribe({
      next: (lessons) => this.lessons.set(lessons),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected time(value: string): string {
    return value.slice(0, 5);
  }
}
