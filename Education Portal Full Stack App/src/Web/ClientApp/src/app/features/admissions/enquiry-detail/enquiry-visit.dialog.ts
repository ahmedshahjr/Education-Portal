import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../../core/http/problem-details';
import { readyToSave } from '../../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../../shared/components/entity-form/form-dialog.component';
import { AdmissionEnquiryDto, AdmissionsClient, RequestCampusVisitCommand } from '../../../web-api-client';

/** Plans a visit of the family to the campus of the enquiry (EDP-28). */
@Component({
  selector: 'app-enquiry-visit-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enquiry-visit.dialog.html',
})
export class EnquiryVisitDialog {
  protected readonly data = inject<AdmissionEnquiryDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<EnquiryVisitDialog, boolean>>(MatDialogRef);
  private readonly client = inject(AdmissionsClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    scheduledAt: ['', Validators.required],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    const { id: enquiryId, campusId } = this.data;
    this.client.requestVisit(enquiryId, new RequestCampusVisitCommand({ enquiryId, campusId, scheduledAt: new Date(this.form.getRawValue().scheduledAt) })).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
