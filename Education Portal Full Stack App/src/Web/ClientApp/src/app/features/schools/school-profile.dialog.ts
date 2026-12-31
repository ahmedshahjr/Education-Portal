import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { SchoolsClient, SchoolSummaryDto, UpdateSchoolCommand } from '../../web-api-client';

/** A host name such as school1.com or localhost, the same shape the server accepts (School.IsValidDomain). */
const HOST_NAME = /^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)*$/i;

/**
 * Changes a school's name and the domain it is reached on. The domain of the master tenant cannot change, so its field is
 * locked. Closes with the school as the server now holds it, or with nothing.
 */
@Component({
  selector: 'app-school-profile-dialog',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, FormDialogComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-profile.dialog.html',
})
export class SchoolProfileDialog {
  protected readonly school = inject<SchoolSummaryDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<SchoolProfileDialog, SchoolSummaryDto>>(MatDialogRef);
  private readonly schools = inject(SchoolsClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: [this.school.name, [Validators.required, Validators.maxLength(200)]],
    domain: [
      { value: this.school.domain, disabled: this.school.isMaster },
      [Validators.required, Validators.maxLength(253), Validators.pattern(HOST_NAME)],
    ],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    const name = value.name.trim();
    const domain = value.domain.trim().toLowerCase();

    this.saving.set(true);
    this.errors.set([]);
    this.schools.updateSchool(this.school.id, new UpdateSchoolCommand({ name, domain })).subscribe({
      next: () => {
        this.toast.success($localize`:@@profile.saved:School saved.`);
        this.dialogRef.close(new SchoolSummaryDto({ ...this.school, name, domain }));
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
