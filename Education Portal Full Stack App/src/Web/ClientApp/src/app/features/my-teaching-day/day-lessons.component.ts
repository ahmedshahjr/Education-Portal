import { ChangeDetectionStrategy, Component, input, OnChanges, OnInit, signal, SimpleChanges } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { classLevelLabel } from '../school-page/school-page.labels';
import { ClassLevel, TimetableSlotDto } from '../../web-api-client';

/** A lesson row: a timetable slot, plus the cover and class fields that My Teaching Day adds (absent on other screens). */
export type DayLesson = Pick<TimetableSlotDto, 'id' | 'courseId' | 'courseName' | 'start' | 'end' | 'room' | 'campusId'> & { isSubstituteCover?: boolean; level?: ClassLevel; academicYear?: string };

/** One day's lessons as a list, with its loading, empty and error states. The page supplies the load. */
@Component({
  selector: 'app-day-lessons',
  imports: [EmptyStateComponent, LoadingStateComponent, MatButtonModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './day-lessons.component.html',
  styleUrl: './day-lessons.component.css',
})
export class DayLessonsComponent implements OnInit, OnChanges {
  /** Loads the day's lessons. Called on start and again on Try again. */
  readonly source = input.required<() => Observable<DayLesson[]>>();

  /** Changing this key (the day or the campus filter) loads the lessons again. */
  readonly reloadKey = input<string>('');

  /** The day the lessons are for, sent on to the attendance register (EDP-63). */
  readonly day = input<string>('');

  /** Whether the Attendance module is on, so each lesson offers Mark attendance. */
  readonly attendanceOn = input(false);

  /** Whether the LMS module is on, so each lesson offers Open homework with its course. */
  readonly homeworkOn = input(false);

  protected readonly lessons = signal<readonly DayLesson[] | null>(null);
  protected readonly levelLabel = classLevelLabel;
  protected readonly loadError = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['reloadKey'] && !changes['reloadKey'].firstChange) {
      this.load();
    }
  }

  protected load(): void {
    this.loadError.set(null);
    this.lessons.set(null);
    this.source()().subscribe({
      next: (rows) => this.lessons.set(rows),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** The start or end time as HH:mm, from the server's time of day. */
  protected time(value: string): string {
    return value.slice(0, 5);
  }
}
