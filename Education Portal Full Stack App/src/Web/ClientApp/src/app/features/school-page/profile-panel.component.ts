import { ChangeDetectionStrategy, Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, ModuleCode, SchoolProfileClient, SchoolProfileDto } from '../../web-api-client';
import { genderPolicyLabel } from './school-page.labels';

/**
 * Shows the text of the school's public page and whether visitors can see it. The school chooses when to publish the page, and
 * can take it down again; the text is written on its own page.
 */
@Component({
  selector: 'app-profile-panel',
  imports: [RouterLink, MatButtonModule, MatCardModule, HasRightDirective, StatusBadgeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './profile-panel.component.html',
  styleUrl: './school-page.css',
})
export class ProfilePanelComponent {
  private readonly client = inject(SchoolProfileClient);
  private readonly toast = inject(ToastService);

  protected readonly schoolModule = ModuleCode.School;
  protected readonly rightEdit = AccessRight.Edit;
  protected readonly policyLabel = genderPolicyLabel;
  protected readonly profile = signal<SchoolProfileDto | null>(null);
  protected readonly published = linkedSignal(() => this.profile()?.isPublished ?? false);
  /** A school that has not written its page yet gets an empty one back. Publishing needs a written page. */
  protected readonly saved = computed(() => !!this.profile()?.tagline);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  constructor() {
    this.client.getSchoolProfile(undefined).subscribe({
      next: (profile) => this.profile.set(profile),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  protected publish(): void {
    this.run(this.client.publishSchoolProfile(undefined), $localize`:@@schoolPage.published:School page published.`, true);
  }

  protected unpublish(): void {
    this.run(this.client.unpublishSchoolProfile(undefined), $localize`:@@schoolPage.unpublished:School page taken down.`, false);
  }

  private run(request: Observable<unknown>, done: string, published: boolean): void {
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.published.set(published);
        this.toast.success(done);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
