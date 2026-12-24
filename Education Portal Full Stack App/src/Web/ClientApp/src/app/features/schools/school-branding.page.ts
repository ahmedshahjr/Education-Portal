import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { ToastService } from '../../shared/services/toast.service';
import { BrandingService } from '../../core/branding/branding.service';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { BrandingDto, SchoolsClient, SchoolSummaryDto } from '../../web-api-client';
import { BrandingChanges, toFileParameter } from '../branding/branding-changes';
import { BrandingEditorComponent } from '../branding/branding-editor.component';

/** Master portal: one school's branding (colours, logo, favicon), reached from the schools list. */
@Component({
  selector: 'app-school-branding-page',
  imports: [RouterLink, MatButtonModule, BrandingEditorComponent, EmptyStateComponent, LoadingStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-branding.page.html',
  styleUrl: './school-branding.page.css',
})
export class SchoolBrandingPage {
  private readonly route = inject(ActivatedRoute);
  private readonly schools = inject(SchoolsClient);
  private readonly brandingService = inject(BrandingService);
  private readonly toast = inject(ToastService);

  protected readonly school = signal<SchoolSummaryDto | null>(null);
  protected readonly branding = signal<BrandingDto | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  constructor() {
    this.load();
  }

  protected load(): void {
    const id = this.route.snapshot.paramMap.get('schoolId') ?? '';
    this.loadError.set(null);
    this.schools.getSchool(id).subscribe({
      next: (school) => {
        this.school.set(school);
        this.schools.getSchoolBranding(school.id).subscribe({
          next: (branding) => this.branding.set(branding),
          error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
        });
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  protected save(school: SchoolSummaryDto, changes: BrandingChanges): void {
    this.saving.set(true);
    this.errors.set([]);
    this.schools
      .updateSchoolBranding(
        school.id,
        changes.accentColor,
        changes.sidebarColor,
        toFileParameter(changes.logo),
        changes.removeLogo,
        toFileParameter(changes.favicon),
        changes.removeFavicon
      )
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.toast.success($localize`:@@schools.brandingSaved:Branding of ${school.name}:SCHOOL: saved`);
          this.load();
          if (school.isMaster) {
            this.brandingService.load().subscribe();
          }
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }
}
