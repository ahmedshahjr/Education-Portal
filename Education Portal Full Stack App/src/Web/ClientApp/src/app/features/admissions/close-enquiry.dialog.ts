import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { AdmissionEnquiryDto, AdmissionsClient, ChangeEnquiryStatusCommand, EnquiryStatus } from '../../web-api-client';
import { ENQUIRY_CLOSING_REASON_MAX_LENGTH } from './enquiry-limits';

/** Closes or rejects an open enquiry with the reason the school gives (EDP-28). */
@Component({
  selector: 'app-close-enquiry-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './close-enquiry.dialog.html',
})
export class CloseEnquiryDialog {
  protected readonly enquiry = inject<AdmissionEnquiryDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<CloseEnquiryDialog, boolean>>(MatDialogRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly client = inject(AdmissionsClient);
  private readonly toast = inject(ToastService);

  protected readonly reasonMax = ENQUIRY_CLOSING_REASON_MAX_LENGTH;

  /** The two ways a school ends an enquiry: the family withdrew (Closed) or the school declines (Rejected). */
  protected readonly outcomes = { closed: EnquiryStatus.Closed, rejected: EnquiryStatus.Rejected };

  protected readonly form = inject(FormBuilder).nonNullable.group({
    outcome: ['' as EnquiryStatus | '', Validators.required],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(ENQUIRY_CLOSING_REASON_MAX_LENGTH)]],
  });

  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  /** Closes the enquiry with the reason the school gave. The server requires the reason, and so does this form. */
  protected save(): void {
    const { outcome, reason } = this.form.getRawValue();
    if (this.saving() || !readyToSave(this.form, this.host) || !outcome) {
      return;
    }

    this.saving.set(true);
    this.errors.set([]);
    this.client
      .changeEnquiryStatus(
        this.enquiry.id,
        new ChangeEnquiryStatusCommand({
          enquiryId: this.enquiry.id,
          status: outcome,
          closingReason: reason.trim(),
        }),
      )
      .subscribe({
        next: () => {
          this.toast.success(
            outcome === EnquiryStatus.Closed
              ? $localize`:@@admissions.closedDone:Enquiry closed.`
              : $localize`:@@admissions.rejectedDone:Enquiry rejected.`,
          );
          this.dialogRef.close(true);
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.errors.set(problemMessages(error));
        },
      });
  }
}
