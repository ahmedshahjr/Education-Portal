import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../../core/http/problem-details';
import { readyToSave } from '../../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../../shared/components/entity-form/form-dialog.component';
import { AddEnquiryFollowUpCommand, AdmissionEnquiryDto, AdmissionsClient, FollowUpKind } from '../../../web-api-client';

/** The limit the server checks on a follow-up note, repeated here (EnquiryFollowUp). */
const FOLLOW_UP_NOTE_MAX_LENGTH = 1000;

/** Records a contact with the family, and when to contact them again (EDP-28). */
@Component({
  selector: 'app-enquiry-follow-up-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enquiry-follow-up.dialog.html',
})
export class EnquiryFollowUpDialog {
  protected readonly data = inject<AdmissionEnquiryDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<EnquiryFollowUpDialog, boolean>>(MatDialogRef);
  private readonly client = inject(AdmissionsClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly noteMax = FOLLOW_UP_NOTE_MAX_LENGTH;
  protected readonly kinds = Object.values(FollowUpKind);
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    kind: [FollowUpKind.Call as FollowUpKind, Validators.required],
    note: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(FOLLOW_UP_NOTE_MAX_LENGTH)]],
    /** When to contact the family again. Optional. */
    scheduledFor: [''],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    const { kind, note, scheduledFor } = this.form.getRawValue();
    const enquiryId = this.data.id;
    const command = new AddEnquiryFollowUpCommand({ enquiryId, kind, note: note.trim(), scheduledFor: scheduledFor ? new Date(scheduledFor) : undefined });
    this.client.addFollowUp(enquiryId, command).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
