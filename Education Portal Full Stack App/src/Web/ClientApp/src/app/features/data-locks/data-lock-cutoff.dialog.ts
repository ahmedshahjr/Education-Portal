import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { merge, Observable } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { pickerControl, pickerErrorState } from '../../shared/date/picker-date';
import { BulkSetPeriodCutoffCommand, DataLockGroup, DataLockSection, DataLocksClient, IPeriodLockDto, SetPeriodCutoffCommand } from '../../web-api-client';
import { groupLabel, groupOfSection, LOCK_GROUPS, sectionLabel } from './data-locks.labels';
import { apiDateToKey, fromDateKey, isBackwardMove, REASON_MAX_LENGTH, toDateKey } from './data-locks.logic';

export interface DataLockCutoffData {
  readonly campusId: string;
  readonly campusName: string;
  /** The section to set the date of, or null to choose a whole module group. */
  readonly section: DataLockSection | null;
  /** The locks of the campus as they are now, to know when a date moves back. */
  readonly sections: readonly IPeriodLockDto[];
}

/** A cutoff date is never in the future (today is the local day of the browser). */
function notInFuture(control: AbstractControl): ValidationErrors | null {
  return control.value > toDateKey(new Date()) ? { future: true } : null;
}

/** Sets the last closed day of one section, or of every section of a module group (EDP-6). A date that moves back reopens days, so it needs a reason. */
@Component({
  selector: 'app-data-lock-cutoff-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './data-lock-cutoff.dialog.html',
})
export class DataLockCutoffDialog {
  private readonly data = inject<DataLockCutoffData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<DataLockCutoffDialog, boolean>>(MatDialogRef);
  private readonly locks = inject(DataLocksClient);
  private readonly formBuilder = inject(FormBuilder).nonNullable;
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly section = this.data.section;
  protected readonly heading = this.section
    ? $localize`:@@dataLocks.cutoffHeading:Set the cutoff date`
    : $localize`:@@dataLocks.groupHeading:Lock a whole module group`;
  protected readonly subject = this.section ? `${sectionLabel(this.section)}, ${this.data.campusName}` : this.data.campusName;
  protected readonly groups = LOCK_GROUPS;
  protected readonly groupName = groupLabel;
  protected readonly maxReason = REASON_MAX_LENGTH;
  protected readonly pickerControl = pickerControl;
  protected readonly pickerErrorState = pickerErrorState;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = this.formBuilder.group({
    group: ['' as DataLockGroup | '', this.section ? [] : [Validators.required]],
    cutoffDate: [this.section ? this.cutoffOf(this.section) : '', [Validators.required, notInFuture]],
    reason: ['', [Validators.maxLength(REASON_MAX_LENGTH), (control: AbstractControl) => this.reasonNeeded(control)]],
  });

  constructor() {
    const { group, cutoffDate, reason } = this.form.controls;
    merge(group.valueChanges, cutoffDate.valueChanges)
      .pipe(takeUntilDestroyed())
      .subscribe(() => reason.updateValueAndValidity());
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    this.request().subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  private request(): Observable<unknown> {
    const { group, cutoffDate, reason } = this.form.getRawValue();
    const change = { campusId: this.data.campusId, cutoffDate: fromDateKey(cutoffDate), reason: reason.trim() || undefined };
    return this.section
      ? this.locks.setCutoff(undefined, new SetPeriodCutoffCommand({ ...change, section: this.section }))
      : this.locks.setGroupCutoff(undefined, new BulkSetPeriodCutoffCommand({ ...change, group: group as DataLockGroup }));
  }

  private cutoffOf(section: DataLockSection): string {
    return apiDateToKey(this.data.sections.find((row) => row.section === section)?.cutoffDate);
  }

  /** The server's rule: a reason is needed when the date of any section moves back. */
  private reasonNeeded(control: AbstractControl<string>): ValidationErrors | null {
    const next = control.parent?.get('cutoffDate')?.value as string | undefined;
    if (!next || control.value.trim() !== '') {
      return null;
    }
    const group = control.parent?.get('group')?.value as DataLockGroup | '';
    const changed = this.data.sections.filter(({ section }) => (this.section ? section === this.section : group !== '' && groupOfSection(section) === group));
    return changed.some((row) => isBackwardMove(apiDateToKey(row.cutoffDate), next)) ? { required: true } : null;
  }
}
