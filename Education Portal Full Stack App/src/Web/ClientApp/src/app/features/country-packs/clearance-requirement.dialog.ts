import { ChangeDetectionStrategy, Component, effect, ElementRef, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AddClearanceRequirementCommand,
  ClearanceRequirementDto,
  ClearanceType,
  CountryPacksClient,
  Department,
  NonTeachingDepartment,
  StaffTrack,
  Track,
} from '../../web-api-client';
import { clearanceTypeLabel, departmentLabel, trackLabel } from '../staff/staff.logic';

export interface ClearanceRequirementData {
  /** The country pack's code. */
  readonly code: string;
  /** What the pack requires now, to refuse the same clearance twice. */
  readonly requirements: readonly ClearanceRequirementDto[];
}

/** Adds a clearance a country pack requires of staff (EDP-53). Closes with true after a save. */
@Component({
  selector: 'app-clearance-requirement-dialog',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatSelectModule, FormDialogComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './clearance-requirement.dialog.html',
})
export class ClearanceRequirementDialog {
  private readonly data = inject<ClearanceRequirementData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ClearanceRequirementDialog, boolean>>(MatDialogRef);
  private readonly client = inject(CountryPacksClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly types = Object.values(ClearanceType);
  protected readonly tracks = Object.values(StaffTrack);
  protected readonly departments = Object.values(NonTeachingDepartment);
  protected readonly typeLabel = clearanceTypeLabel;
  protected readonly trackLabel = trackLabel;
  protected readonly departmentLabel = departmentLabel;

  /** Empty track or department means every staff member (or every department). */
  readonly form = this.formBuilder.nonNullable.group(
    {
      type: this.formBuilder.nonNullable.control<ClearanceType | ''>('', Validators.required),
      track: this.formBuilder.nonNullable.control<StaffTrack | ''>(''),
      department: this.formBuilder.nonNullable.control<NonTeachingDepartment | ''>({ value: '', disabled: true }),
    },
    { validators: (group) => this.duplicate(group) },
  );

  private readonly track = toSignal(this.form.controls.track.valueChanges, { initialValue: '' as StaffTrack | '' });

  constructor() {
    // A department belongs to non-teaching staff only (the server's ClearanceDepartmentNeedsNonTeaching).
    effect(() => {
      const department = this.form.controls.department;
      if (this.track() === StaffTrack.NonTeaching) {
        department.enable();
      } else {
        department.reset('');
        department.disable();
      }
    });
  }

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { type, track, department } = this.form.getRawValue();
    const command = new AddClearanceRequirementCommand({
      type: type as ClearanceType,
      track: (track || undefined) as unknown as Track | undefined,
      department: (department || undefined) as unknown as Department | undefined,
    });
    this.saving.set(true);
    this.errors.set([]);
    this.client.addClearanceRequirement(this.data.code, command).subscribe({
      next: () => {
        this.toast.success($localize`:@@countryPackClearances.added:Required clearance added.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  /** The server refuses the same clearance twice for the same track and department (ClearanceRequirementExists). */
  private duplicate(group: AbstractControl): ValidationErrors | null {
    const type = group.get('type')?.value as string;
    const track = group.get('track')?.value as string;
    const departmentControl = group.get('department');
    const department = departmentControl?.enabled ? (departmentControl.value as string) : '';
    const exists = this.data.requirements.some(
      (item) => item.type === type && (item.track ?? '') === track && (item.department ?? '') === department,
    );
    return exists ? { duplicate: true } : null;
  }
}
