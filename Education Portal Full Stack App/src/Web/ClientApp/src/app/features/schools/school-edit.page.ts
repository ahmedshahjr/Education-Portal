import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { SchoolsClient, SchoolSummaryDto } from '../../web-api-client';
import { SchoolEditComponent } from './school-edit.component';

/** Master portal: one school's own screen (profile, plan and modules, invoices), reached from the schools list. */
@Component({
  selector: 'app-school-edit-page',
  imports: [RouterLink, MatButtonModule, SchoolEditComponent, EmptyStateComponent, LoadingStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-edit.page.html',
  styleUrl: './school-edit.page.css',
})
export class SchoolEditPage {
  private readonly route = inject(ActivatedRoute);
  private readonly schools = inject(SchoolsClient);

  protected readonly school = signal<SchoolSummaryDto | null>(null);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    const id = this.route.snapshot.paramMap.get('schoolId') ?? '';
    this.loadError.set(null);
    this.school.set(null);
    this.schools.getSchool(id).subscribe({
      next: (school) => this.school.set(school),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }
}
