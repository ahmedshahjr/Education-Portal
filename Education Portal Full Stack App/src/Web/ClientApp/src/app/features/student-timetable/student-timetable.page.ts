import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StudentPortalClient, TimetableSlotDto } from '../../web-api-client';

/**
 * The student's own lessons for today (EDP-64), read from the my-day endpoint. The server returns only the classes the student
 * is enrolled in, so the screen does not filter by student.
 */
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

  constructor() {
    this.load();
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
