import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { MySectionAttendanceDto, StudentPortalClient } from '../../web-api-client';

/**
 * The signed-in student's own attendance per course (EDP-64). The server returns only the student's own marks from the saved
 * daily registers. For anyone who is not a student the list is empty. Read only.
 */
@Component({
  selector: 'app-student-attendance-page',
  imports: [MatCardModule, PageHeaderComponent, LoadingStateComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-attendance.page.html',
  styleUrl: './student-attendance.page.css',
})
export class StudentAttendancePage {
  private readonly studentPortal = inject(StudentPortalClient);

  protected readonly courses = signal<readonly MySectionAttendanceDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.studentPortal.getMyAttendance().subscribe({
      next: (courses) => this.courses.set(courses),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected percentage(value: number | undefined): string {
    return value === undefined ? '—' : `${value}%`;
  }
}
