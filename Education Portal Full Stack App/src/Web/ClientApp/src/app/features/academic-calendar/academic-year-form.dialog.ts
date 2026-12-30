import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { ACADEMIC_YEAR_MAX_DAYS, endsOnOrAfterStartValidator, spanUnderDaysValidator } from '../../shared/validation/date-validators';
import { AcademicYearsClient, AcademicYearStatus, CreateAcademicYearCommand, UpdateAcademicYearCommand } from '../../web-api-client';
import { yearStatusOptions } from './academic-calendar.labels';
import { YearRow } from './academic-year.rows';

/** Adds an academic year, or edits the one in the dialog's data. Closes with true when it is saved. */
@Component({
  selector: 'app-academic-year-form-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatCheckboxModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './academic-year-form.dialog.html',
})
export class AcademicYearFormDialog {
  /** The year to edit, or null to add one. */
  protected readonly year = inject<YearRow | null>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<AcademicYearFormDialog, boolean>>(MatDialogRef);
  private readonly client = inject(AcademicYearsClient);
  private readonly toast = inject(ToastService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly heading = this.year
    ? $localize`:@@academicCalendar.editYearHeading:Edit academic year`
    : $localize`:@@academicCalendar.addYearHeading:Add an academic year`;
  protected readonly statuses = yearStatusOptions();
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = this.formBuilder.group(
    {
      name: this.formBuilder.nonNullable.control(this.year?.name ?? '', [Validators.required, Validators.maxLength(20)]),
      startDate: this.formBuilder.control<Date | null>(this.year?.startDate ?? null, Validators.required),
      endDate: this.formBuilder.control<Date | null>(this.year?.endDate ?? null, Validators.required),
      isCurrent: this.formBuilder.nonNullable.control(this.year?.isCurrent ?? false),
      status: this.formBuilder.nonNullable.control(this.year?.status ?? AcademicYearStatus.Planned),
    },
    {
      validators: [
        endsOnOrAfterStartValidator('startDate', 'endDate'),
        spanUnderDaysValidator('startDate', 'endDate', ACADEMIC_YEAR_MAX_DAYS),
      ],
    }
  );

  protected save(): void {
    const { startDate, endDate, ...value } = this.form.getRawValue();
    if (this.saving() || !readyToSave(this.form, this.host) || startDate === null || endDate === null) {
      return;
    }
    const fields = { name: value.name.trim(), startDate, endDate };
    const request: Observable<unknown> = this.year
      ? this.client.updateAcademicYear(undefined, this.year.id, new UpdateAcademicYearCommand({ ...fields, status: value.status }))
      : this.client.createAcademicYear(undefined, new CreateAcademicYearCommand({ ...fields, isCurrent: value.isCurrent }));
    this.saving.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.toast.success($localize`:@@academicCalendar.yearSaved:Academic year saved.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
