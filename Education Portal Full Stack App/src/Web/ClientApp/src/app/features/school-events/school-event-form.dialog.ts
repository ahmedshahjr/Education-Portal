import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { endsAfterStartValidator } from '../../shared/validation/date-validators';
import { CreateSchoolEventCommand, EventAudience, SchoolEventsClient } from '../../web-api-client';
import { audienceLabel, EVENT_AUDIENCES, EVENT_DESCRIPTION_MAX_LENGTH, EVENT_TITLE_MAX_LENGTH } from './school-events.logic';

/** Adds an event for everyone, staff, parents or students. Times are typed in the user's time zone. Closes with true when saved. */
@Component({
  selector: 'app-school-event-form-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './school-event-form.dialog.html',
})
export class SchoolEventFormDialog {
  private readonly dialogRef = inject<MatDialogRef<SchoolEventFormDialog, boolean>>(MatDialogRef);
  private readonly client = inject(SchoolEventsClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly audiences = EVENT_AUDIENCES;
  protected readonly audienceLabel = audienceLabel;
  protected readonly titleMax = EVENT_TITLE_MAX_LENGTH;
  protected readonly descriptionMax = EVENT_DESCRIPTION_MAX_LENGTH;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group(
    {
      title: ['', [Validators.required, Validators.maxLength(EVENT_TITLE_MAX_LENGTH)]],
      description: ['', Validators.maxLength(EVENT_DESCRIPTION_MAX_LENGTH)],
      startsAt: ['', Validators.required],
      endsAt: ['', Validators.required],
      audience: [EventAudience.All as EventAudience, Validators.required],
    },
    { validators: [endsAfterStartValidator('startsAt', 'endsAt')] }
  );

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    const command = new CreateSchoolEventCommand({
      title: value.title.trim(),
      description: value.description.trim() || undefined,
      startsAt: new Date(value.startsAt),
      endsAt: new Date(value.endsAt),
      audience: value.audience,
    });
    this.saving.set(true);
    this.errors.set([]);
    this.client.createSchoolEvent(command).subscribe({
      next: () => {
        this.toast.success($localize`:@@events.saved:Event added.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
