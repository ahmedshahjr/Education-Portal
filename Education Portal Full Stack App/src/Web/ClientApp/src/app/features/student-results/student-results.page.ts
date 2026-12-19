import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { MyTermResultDto, StudentPortalClient } from '../../web-api-client';

/**
 * The signed-in student's own published results (EDP-64). The server returns only the student's approved marks in published
 * terms; a draft or an unpublished term is never listed. For anyone who is not a student the list is empty.
 */
@Component({
  selector: 'app-student-results-page',
  imports: [MatCardModule, PageHeaderComponent, LoadingStateComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-results.page.html',
  styleUrl: './student-results.page.css',
})
export class StudentResultsPage {
  private readonly studentPortal = inject(StudentPortalClient);

  protected readonly terms = signal<readonly MyTermResultDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.studentPortal.getMyPublishedResults().subscribe({
      next: (terms) => this.terms.set(terms),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected percentage(value: number): string {
    return `${value}%`;
  }
}
