import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { AssignmentSubmissionMode, MyHomeworkDto, StudentPortalClient } from '../../web-api-client';

/**
 * The homework published to the signed-in student's classes (EDP-64). The server returns only the classes the student is enrolled
 * in, soonest due first. Read only; submitting work is not part of this screen yet.
 */
@Component({
  selector: 'app-student-homework-page',
  imports: [LocalDatePipe, MatCardModule, PageHeaderComponent, LoadingStateComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-homework.page.html',
  styleUrl: './student-homework.page.css',
})
export class StudentHomeworkPage {
  private readonly studentPortal = inject(StudentPortalClient);

  protected readonly assignments = signal<readonly MyHomeworkDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly submissionMode = AssignmentSubmissionMode;

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.studentPortal.getMyHomework().subscribe({
      next: (items) => this.assignments.set(items),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }
}
