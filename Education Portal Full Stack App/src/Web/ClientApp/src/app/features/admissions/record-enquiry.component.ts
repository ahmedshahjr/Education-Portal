import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { ToastService } from '../../shared/services/toast.service';
import { phoneValidator, PHONE_MAX_LENGTH } from '../../shared/validation/contact-validators';
import { AdmissionsClient, ClassLevel, CreateAdmissionEnquiryCommand, EnquiryChannel } from '../../web-api-client';
import { localDate } from './calendar-day';
import { childAgeValidator } from './enquiry-age';
import { enquiryLevelLabel } from './enquiry-level-label';
import { ENQUIRY_MESSAGE_MAX_LENGTH, ENQUIRY_NAME_MAX_LENGTH } from './enquiry-limits';

/** Records an enquiry taken by phone or in person on the chosen campus (T-006.1). */
@Component({
  selector: 'app-record-enquiry',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './record-enquiry.component.html',
  styleUrl: './admissions.css',
})
export class RecordEnquiryComponent {
  private readonly client = inject(AdmissionsClient);
  private readonly toast = inject(ToastService);

  readonly campusId = input.required<string | null>();
  readonly saved = output<void>();
  readonly cancelled = output<void>();

  protected readonly childMax = ENQUIRY_NAME_MAX_LENGTH;
  protected readonly phoneMax = PHONE_MAX_LENGTH;
  protected readonly messageMax = ENQUIRY_MESSAGE_MAX_LENGTH;
  protected readonly levels = Object.values(ClassLevel);
  protected readonly levelLabel = enquiryLevelLabel;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    channel: [EnquiryChannel.Phone as EnquiryChannel, Validators.required],
    childName: ['', [Validators.required, Validators.maxLength(ENQUIRY_NAME_MAX_LENGTH)]],
    /** As yyyy-MM-dd. The server refuses a child younger than 3 or older than 30, so the form says so first. */
    dateOfBirth: ['', [Validators.required, childAgeValidator]],
    level: ['' as ClassLevel | '', Validators.required],
    parentName: ['', [Validators.required, Validators.maxLength(ENQUIRY_NAME_MAX_LENGTH)]],
    phone: ['', [Validators.required, phoneValidator]],
    message: ['', [Validators.maxLength(ENQUIRY_MESSAGE_MAX_LENGTH)]],
  });

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const campusId = this.campusId();
    if (!campusId) {
      return;
    }

    const value = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.client
      .createEnquiry(
        new CreateAdmissionEnquiryCommand({
          campusId,
          channel: value.channel,
          childName: value.childName.trim(),
          dateOfBirth: localDate(value.dateOfBirth),
          level: value.level as unknown as CreateAdmissionEnquiryCommand['level'],
          parentName: value.parentName.trim(),
          phone: value.phone.trim(),
          message: value.message.trim() || undefined,
        }),
      )
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.toast.success($localize`:@@admissions.saved:Enquiry recorded.`);
          this.saved.emit();
        },
        error: (err) => {
          this.busy.set(false);
          this.errors.set(problemMessages(err));
        },
      });
  }
}
