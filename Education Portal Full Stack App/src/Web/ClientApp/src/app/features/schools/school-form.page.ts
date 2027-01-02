import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatDialogRef } from '@angular/material/dialog';
import { MatSelectModule } from '@angular/material/select';
import { Router } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { domainValidator } from '../../shared/validation/domain-validators';
import { CountriesClient, CountryDto, CreateSchoolCommand, DataRegion, DataRegion2, SchoolsClient } from '../../web-api-client';
import { PASSWORD_MAX_LENGTH, PASSWORD_MIN_LENGTH, SCHOOL_NAME_MAX_LENGTH } from './school-limits';

const GENERATED_PASSWORD_LENGTH = 20;

/** Every country is loaded at once for the picker. */
const ALL_COUNTRIES = 100;

/**
 * Adds a school with its domain, country, data region and first administrator (/schools/new). The administrator gets a one-time
 * password from the master tenant and must replace it at first sign-in. The checks mirror the server's (SEC-INPUT-01),
 * which has the final say, including the full password policy.
 */
@Component({
  selector: 'app-school-form-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, FormPageComponent, FormSectionComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-form.page.html',
})
export class SchoolFormPage implements HasUnsavedChanges {
  private readonly schools = inject(SchoolsClient);
  private readonly router = inject(Router);
  private readonly dialogRef = inject<MatDialogRef<SchoolFormPage, boolean>>(MatDialogRef, { optional: true });
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly countries = signal<readonly CountryDto[]>([]);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly heading = $localize`:@@schoolForm.title:Add a school`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [{ label: $localize`:@@schools.title:Schools`, route: '/schools' }, { label: this.heading }];

  protected readonly regions = DataRegion;
  protected readonly nameMaxLength = SCHOOL_NAME_MAX_LENGTH;
  protected readonly passwordMaxLength = PASSWORD_MAX_LENGTH;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(SCHOOL_NAME_MAX_LENGTH)]],
    domain: ['', [Validators.required, domainValidator]],
    countryId: [null as string | null],
    dataRegion: [null as DataRegion | null],
    administratorEmail: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    administratorPassword: [
      '',
      [Validators.required, Validators.minLength(PASSWORD_MIN_LENGTH), Validators.maxLength(PASSWORD_MAX_LENGTH)],
    ],
  });

  constructor() {
    inject(CountriesClient)
      .getCountries(1, ALL_COUNTRIES)
      .subscribe({
        next: (page) => this.countries.set(page.items),
        error: (error: unknown) => this.errors.set(problemMessages(error)),
      });
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(saved = false): void {
    if (this.dialogRef) {
      this.dialogRef.close(saved);
      return;
    }
    void this.router.navigate(['/schools']);
  }

  /** Fills in a random password from the browser's cryptographic generator, so the master need not invent one. */
  protected generatePassword(): void {
    const alphabet = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789';
    const bytes = crypto.getRandomValues(new Uint32Array(GENERATED_PASSWORD_LENGTH));
    const password = Array.from(bytes, (value) => alphabet[value % alphabet.length]).join('');
    this.form.controls.administratorPassword.setValue(password);
    this.form.controls.administratorPassword.markAsTouched();
    this.form.controls.administratorPassword.markAsDirty();
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }

    const value = this.form.getRawValue();
    const name = value.name.trim();
    const domain = value.domain.trim().toLowerCase();
    const command = new CreateSchoolCommand({
      name,
      domain,
      countryId: value.countryId ?? undefined,
      // NSwag types a nullable enum as an empty class (DataRegion2); on the wire it is the enum's name, as here.
      dataRegion: (value.dataRegion ?? undefined) as unknown as DataRegion2 | undefined,
      administratorEmail: value.administratorEmail.trim(),
      administratorPassword: value.administratorPassword,
    });

    this.busy.set(true);
    this.errors.set([]);
    this.schools.createSchool(command).subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success($localize`:@@schools.created:${name}:SCHOOL: added. Its administrator signs in on ${domain}:DOMAIN: and must change the one-time password.`);
        this.back(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }
}
