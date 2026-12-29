import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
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

/** One row of the week grid: a start time, and for each day of the week the lessons that start then (EDP-64). */
export interface WeekGridRow {
  readonly start: string;
  readonly cells: readonly (readonly StudentLessonDto[])[];
}

/**
 * The student's own lessons for today (EDP-64), read from the my-day endpoint. The server returns only the classes the student
 * is enrolled in, so the screen does not filter by student.
 */
@Component({
  selector: 'app-student-timetable-page',
  imports: [MatTableModule, LocalDatePipe, MatCardModule, PageHeaderComponent, LoadingStateComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-timetable.page.html',
  styleUrl: './student-timetable.page.scss',
})
export class StudentTimetablePage {
  private readonly studentPortal = inject(StudentPortalClient);
  private readonly timetable = inject(StudentTimetableApi);

  /** The columns of the week grid: the start time, then the seven days. */
  protected readonly gridColumns = ['time', 'day0', 'day1', 'day2', 'day3', 'day4', 'day5', 'day6'];

  protected readonly lessons = signal<readonly StudentLessonDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  /** The Monday to Sunday week that holds today, each day with its lessons (EDP-64). */
  protected readonly week = signal<readonly WeekDay[] | null>(null);
  protected readonly weekError = signal<string | null>(null);

  /**
   * The week as a grid: the distinct start times down the side, the seven days across, and the lessons in each cell. Periods
   * are not numbered (the timetable has no period model yet), so a row is a start time.
   */
  protected readonly grid = computed<readonly WeekGridRow[] | null>(() => {
    const days = this.week();
    if (!days) return null;
    const starts = [...new Set(days.flatMap((day) => day.lessons.map((lesson) => lesson.start)))].sort((a, b) => a.localeCompare(b));
    return starts.map((start) => ({
      start,
      cells: days.map((day) => day.lessons.filter((lesson) => lesson.start === start)),
    }));
  });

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
