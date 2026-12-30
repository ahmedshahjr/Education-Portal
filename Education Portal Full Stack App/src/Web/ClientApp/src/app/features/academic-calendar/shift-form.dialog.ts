import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { timeRangeValidator } from '../../shared/validation/date-validators';
import { CreateShiftCommand, IShiftDto, ShiftsClient, UpdateShiftCommand } from '../../web-api-client';
import { fromApiTime, toApiTime } from './academic-calendar.logic';

export interface ShiftFormData {
  readonly campuses: readonly CampusOption[];
  /** The campus a new shift starts with, or empty. */
  readonly campusId: string;
  /** The shift to edit, or null to add one. */
  readonly shift: IShiftDto | null;
}

/** Adds a shift to a campus, or edits one. Closes with true when it is saved. */
@Component({
  selector: 'app-shift-form-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './shift-form.dialog.html',
})
export class ShiftFormDialog {
  protected readonly data = inject<ShiftFormData>(MAT_DIALOG_DATA);
  private readonly shift = this.data.shift;
  private readonly dialogRef = inject<MatDialogRef<ShiftFormDialog, boolean>>(MatDialogRef);
  private readonly client = inject(ShiftsClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly heading = this.shift
    ? $localize`:@@academicCalendar.editShiftHeading:Edit shift`
    : $localize`:@@academicCalendar.addShiftHeading:Add a shift`;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group(
    {
      // A shift stays in its campus; to move it, delete it and add it to the other campus.
      campusId: [{ value: this.shift?.campusId ?? this.data.campusId, disabled: this.shift !== null }, Validators.required],
      name: [this.shift?.name ?? '', [Validators.required, Validators.maxLength(50)]],
      startTime: [fromApiTime(this.shift?.startTime), Validators.required],
      endTime: [fromApiTime(this.shift?.endTime), Validators.required],
    },
    { validators: [timeRangeValidator('startTime', 'endTime')] }
  );

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    const fields = { name: value.name.trim(), startTime: toApiTime(value.startTime), endTime: toApiTime(value.endTime) };
    const request: Observable<unknown> = this.shift
      ? this.client.updateShift(undefined, this.shift.id, new UpdateShiftCommand(fields))
      : this.client.createShift(undefined, new CreateShiftCommand({ campusId: value.campusId, ...fields }));
    this.saving.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.toast.success($localize`:@@academicCalendar.shiftSaved:Shift saved.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
