import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { ClearanceType, RecordStaffClearanceCommand, StaffClearancesClient, UserDetailsDto } from '../../web-api-client';
import { clearanceTypeLabel } from '../staff/staff.logic';

const CLEARANCE_TYPES: readonly ClearanceType[] = [
  ClearanceType.DrivingLicence,
  ClearanceType.PoliceClearance,
  ClearanceType.GoodConductCertificate,
  ClearanceType.TeachingPermit,
  ClearanceType.MedicalFitness,
  ClearanceType.WorkPermit,
];

/** The campus the clearance is recorded on, and the people to choose from. */
export interface StaffClearanceRecordData {
  readonly campusId: string;
  readonly staff: readonly UserDetailsDto[];
}

/** Records a licence or certificate of a staff member, which starts as Pending (EDP-53). */
@Component({
  selector: 'app-staff-clearance-record-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-clearance-record.dialog.html',
})
export class StaffClearanceRecordDialog {
  protected readonly data = inject<StaffClearanceRecordData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<StaffClearanceRecordDialog, boolean>>(MatDialogRef);
  private readonly clearances = inject(StaffClearancesClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly types = CLEARANCE_TYPES;
  protected readonly typeLabel = clearanceTypeLabel;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    staffId: ['', [Validators.required]],
    type: [ClearanceType.DrivingLicence as ClearanceType, [Validators.required]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.saving.set(true);
    this.errors.set([]);
    this.clearances.recordClearance(undefined, new RecordStaffClearanceCommand({ campusId: this.data.campusId, ...this.form.getRawValue() })).subscribe({
      next: () => {
        this.toast.success($localize`:@@staffClearances.recorded:Clearance recorded.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
