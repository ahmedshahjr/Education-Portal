import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Router } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { websiteValidator } from '../../shared/validation/website-validators';
import { SchoolGenderPolicy, SchoolProfileClient, UpdateSchoolProfileCommand } from '../../web-api-client';
import { GENDER_POLICIES, genderPolicyLabel } from './school-page.labels';

export const TAGLINE_MAX_LENGTH = 200;
export const ABOUT_MAX_LENGTH = 4000;
export const VISITING_HOURS_MAX_LENGTH = 200;
export const FIRST_ESTABLISHED_YEAR = 1800;

/**
 * Writes the text of the school's public page: tagline, about, year opened, who it teaches, visiting hours and a virtual tour
 * link. The first save creates the page as a draft; publishing is done on the school page.
 */
@Component({
  selector: 'app-school-profile-form-page',
  imports: [ReactiveFormsModule, FormPageComponent, FormSectionComponent, MatCheckboxModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-profile-form.page.html',
})
export class SchoolProfileFormPage implements HasUnsavedChanges {
  private readonly client = inject(SchoolProfileClient);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@schoolPage.title:School page`, route: '/school-page' },
    { label: $localize`:@@schoolPage.editHeading:Edit the public page` },
  ];
  protected readonly policies = GENDER_POLICIES;
  protected readonly policyLabel = genderPolicyLabel;
  protected readonly taglineMax = TAGLINE_MAX_LENGTH;
  protected readonly aboutMax = ABOUT_MAX_LENGTH;
  protected readonly hoursMax = VISITING_HOURS_MAX_LENGTH;
  protected readonly loaded = signal(false);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    tagline: ['', [Validators.required, Validators.maxLength(TAGLINE_MAX_LENGTH)]],
    about: ['', [Validators.required, Validators.maxLength(ABOUT_MAX_LENGTH)]],
    establishedYear: [null as number | null, [Validators.min(FIRST_ESTABLISHED_YEAR), Validators.max(new Date().getFullYear())]],
    genderPolicy: [SchoolGenderPolicy.CoEducation as SchoolGenderPolicy, Validators.required],
    visitingHours: ['', Validators.maxLength(VISITING_HOURS_MAX_LENGTH)],
    virtualTourUrl: ['', websiteValidator],
    showFeeOnPublicPage: [true],
  });

  constructor() {
    this.client.getSchoolProfile(undefined).subscribe({
      next: (profile) => {
        this.form.reset({
          tagline: profile.tagline,
          about: profile.about,
          establishedYear: profile.establishedYear ?? null,
          genderPolicy: profile.genderPolicy,
          visitingHours: profile.visitingHours ?? '',
          virtualTourUrl: profile.virtualTourUrl ?? '',
          showFeeOnPublicPage: profile.showFeeOnPublicPage,
        });
        this.loaded.set(true);
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(): void {
    void this.router.navigate(['/school-page']);
  }

  protected save(): void {
    // A page that failed to load is never sent: it would overwrite the saved text with an empty form.
    if (this.busy() || !this.loaded() || !readyToSave(this.form, this.host)) {
      return;
    }

    const value = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.client
      .updateSchoolProfile(
        undefined,
        new UpdateSchoolProfileCommand({
          ...value,
          tagline: value.tagline.trim(),
          about: value.about.trim(),
          establishedYear: value.establishedYear ?? undefined,
          visitingHours: value.visitingHours.trim() || undefined,
          virtualTourUrl: value.virtualTourUrl.trim() || undefined,
        }),
      )
      .subscribe({
        next: () => {
          this.form.markAsPristine();
          this.toast.success($localize`:@@schoolPage.profileSaved:School page saved.`);
          this.back();
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.errors.set(problemMessages(error));
          this.host.scrollIntoView?.({ block: 'start' });
        },
      });
  }
}
