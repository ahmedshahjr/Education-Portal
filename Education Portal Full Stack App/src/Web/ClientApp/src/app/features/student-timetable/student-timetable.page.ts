import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StudentPortalClient, TimetableSlotDto, Weekday } from '../../web-api-client';

/** The student's own timetable (EDP-64), grouped by day. Read only; the server returns only the student's own courses. */
@Component({
  selector: 'app-student-timetable-page',
  imports: [MatCardModule, PageHeaderComponent, LoadingStateComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-timetable.page.html',
  styleUrl: './student-timetable.page.css',
})
export class StudentTimetablePage {
  private readonly studentPortal = inject(StudentPortalClient);

  protected readonly lessons = signal<readonly TimetableSlotDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly days = computed(() => {
    const list = this.lessons() ?? [];
    return [...new Set(list.map((lesson) => lesson.day))];
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.studentPortal.getMyTimetable().subscribe({
      next: (lessons) => this.lessons.set(lessons),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected lessonsOn(day: Weekday): readonly TimetableSlotDto[] {
    return (this.lessons() ?? []).filter((lesson) => lesson.day === day);
  }

  protected time(value: string): string {
    return value.slice(0, 5);
  }
}
