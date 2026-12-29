import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { ToastService } from '../../shared/services/toast.service';
import { AdmissionEnquiryDto, AdmissionsClient, ChangeEnquiryStatusCommand, EnquiryStatus } from '../../web-api-client';
import { ENQUIRY_CLOSING_REASON_MAX_LENGTH } from './enquiry-limits';

/** Closes or rejects an open enquiry with the reason the school gives (EDP-28). */
@Component({
  selector: 'app-close-enquiry',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './close-enquiry.component.html',
  styleUrl: './admissions.css',
})
export class CloseEnquiryComponent {
  private readonly client = inject(AdmissionsClient);
  private readonly toast = inject(ToastService);

  readonly enquiries = input.required<readonly AdmissionEnquiryDto[]>();
  readonly done = output<void>();
  readonly cancelled = output<void>();

  protected readonly rejectMax = ENQUIRY_CLOSING_REASON_MAX_LENGTH;

  /** The two ways a school ends an enquiry: the family withdrew (Closed) or the school declines (Rejected). */
  protected readonly outcomes = { closed: EnquiryStatus.Closed, rejected: EnquiryStatus.Rejected };

  protected readonly rejectForm = inject(FormBuilder).nonNullable.group({
    enquiryId: ['', Validators.required],
    outcome: ['' as EnquiryStatus | '', Validators.required],
    reason: ['', [Validators.required, Validators.maxLength(ENQUIRY_CLOSING_REASON_MAX_LENGTH)]],
  });

  protected readonly rejectBusy = signal(false);
  protected readonly rejectErrors = signal<readonly string[]>([]);

  /** Closes the enquiry with the reason the school gave. The server requires the reason, and so does this form. */
  protected reject(): void {
    const value = this.rejectForm.getRawValue();
    const outcome = value.outcome;
    if (this.rejectForm.invalid || !outcome || !value.reason.trim()) {
      this.rejectForm.markAllAsTouched();
      return;
    }

    this.rejectBusy.set(true);
    this.rejectErrors.set([]);
    this.client
      .changeEnquiryStatus(
        value.enquiryId,
        new ChangeEnquiryStatusCommand({
          enquiryId: value.enquiryId,
          status: outcome,
          closingReason: value.reason.trim(),
        }),
      )
      .subscribe({
        next: () => {
          this.rejectBusy.set(false);
          this.toast.success(
            outcome === EnquiryStatus.Closed
              ? $localize`:@@admissions.closedDone:Enquiry closed.`
              : $localize`:@@admissions.rejectedDone:Enquiry rejected.`,
          );
          this.done.emit();
        },
        error: (err) => {
          this.rejectBusy.set(false);
          this.rejectErrors.set(problemMessages(err));
        },
      });
  }
}
