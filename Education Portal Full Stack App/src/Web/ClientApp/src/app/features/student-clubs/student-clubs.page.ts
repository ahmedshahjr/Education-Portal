import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { MyClubDto, StudentPortalClient } from '../../web-api-client';

/**
 * The clubs the signed-in student belongs to (EDP-64). The server returns only the student's own memberships, on campuses the
 * user may see in the Clubs module. Read only.
 */
@Component({
  selector: 'app-student-clubs-page',
  imports: [MatCardModule, PageHeaderComponent, LoadingStateComponent, EmptyStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-clubs.page.html',
  styleUrl: './student-clubs.page.css',
})
export class StudentClubsPage {
  private readonly studentPortal = inject(StudentPortalClient);

  protected readonly clubs = signal<readonly MyClubDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.studentPortal.getMyClubs().subscribe({
      next: (items) => this.clubs.set(items),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }
}
