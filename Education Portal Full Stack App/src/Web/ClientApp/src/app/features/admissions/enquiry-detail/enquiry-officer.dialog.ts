import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../../core/http/problem-details';
import { readyToSave } from '../../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../../shared/components/entity-form/form-dialog.component';
import { AdmissionEnquiryDto, AdmissionsClient, AssignEnquiryOfficerCommand, EnquiryOfficerDto } from '../../../web-api-client';

/** The enquiry and the staff of its campus, which is who the server accepts as its officer. */
export interface EnquiryOfficerData {
  readonly enquiry: AdmissionEnquiryDto;
  readonly officers: readonly EnquiryOfficerDto[];
}

/** Gives the enquiry to a staff member of its campus (EDP-28). */
@Component({
  selector: 'app-enquiry-officer-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enquiry-officer.dialog.html',
})
export class EnquiryOfficerDialog {
  protected readonly data = inject<EnquiryOfficerData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<EnquiryOfficerDialog, boolean>>(MatDialogRef);
  private readonly client = inject(AdmissionsClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    officerId: [this.data.enquiry.assignedOfficerId ?? '', Validators.required],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    const enquiryId = this.data.enquiry.id;
    this.client.assignOfficer(enquiryId, new AssignEnquiryOfficerCommand({ enquiryId, officerId: this.form.getRawValue().officerId })).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
