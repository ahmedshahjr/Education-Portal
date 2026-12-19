import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { weekdayLabel } from '../timetable/timetable.logic';
import { TimetableSlotDto } from '../../web-api-client';
import { MyTeachingDayApi } from './my-teaching-day.api';

/**
 * The teacher's own day (EDP-18): today's lessons, in time order. The server limits the list to the signed-in teacher's
 * courses, so the page only shows what it is given.
 */
@Component({
  selector: 'app-my-teaching-day-page',
  imports: [MatCardModule, PageHeaderComponent, LoadingStateComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-teaching-day.page.html',
  styleUrl: './my-teaching-day.page.css',
})
export class MyTeachingDayPage {
  private readonly api = inject(MyTeachingDayApi);

  protected readonly lessons = signal<readonly TimetableSlotDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.lessons.set(null);
    this.api.listLessons(null).subscribe({
      next: (rows) => this.lessons.set(rows),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected day(lesson: TimetableSlotDto): string {
    return weekdayLabel(lesson.day);
  }

  /** The start or end time as HH:mm, from the server's time of day. */
  protected time(value: string): string {
    return value.slice(0, 5);
  }
}
