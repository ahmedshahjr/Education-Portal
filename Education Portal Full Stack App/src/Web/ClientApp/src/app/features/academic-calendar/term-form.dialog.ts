import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { endsOnOrAfterStartValidator } from '../../shared/validation/date-validators';
import { AcademicYearsClient, CreateTermCommand, UpdateTermCommand } from '../../web-api-client';
import { TermRow, YearRow } from './academic-year.rows';

export interface TermFormData {
  readonly year: YearRow;
  /** The term to edit, or null to add one. */
  readonly term: TermRow | null;
}

/** The order the next term of a year gets: one after its last, up to 12. */
function nextSequence(year: YearRow): number {
  return Math.min(12, Math.max(0, ...year.terms.map((term) => term.sequence)) + 1);
}

/** Adds a term to an academic year, or edits one. Closes with true when it is saved. */
@Component({
  selector: 'app-term-form-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatDatepickerModule, MatFormFieldModule, MatInputModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './term-form.dialog.html',
})
export class TermFormDialog {
  private readonly data = inject<TermFormData>(MAT_DIALOG_DATA);
  protected readonly year = this.data.year;
  private readonly term = this.data.term;
  private readonly dialogRef = inject<MatDialogRef<TermFormDialog, boolean>>(MatDialogRef);
  private readonly client = inject(AcademicYearsClient);
  private readonly toast = inject(ToastService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly heading = this.term
    ? $localize`:@@academicCalendar.editTermHeading:Edit term`
    : $localize`:@@academicCalendar.addTermHeading:Add a term`;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = this.formBuilder.group(
    {
      name: this.formBuilder.nonNullable.control(this.term?.name ?? '', [Validators.required, Validators.maxLength(50)]),
      sequence: this.formBuilder.nonNullable.control(this.term?.sequence ?? nextSequence(this.year), [Validators.required, Validators.min(1), Validators.max(12)]),
      startDate: this.formBuilder.control<Date | null>(this.term?.startDate ?? null, Validators.required),
      endDate: this.formBuilder.control<Date | null>(this.term?.endDate ?? null, Validators.required),
    },
    { validators: [endsOnOrAfterStartValidator('startDate', 'endDate')] }
  );

  protected save(): void {
    const { name, sequence, startDate, endDate } = this.form.getRawValue();
    if (this.saving() || !readyToSave(this.form, this.host) || startDate === null || endDate === null) {
      return;
    }
    const body = { name: name.trim(), sequence, startDate, endDate };
    const request: Observable<unknown> = this.term
      ? this.client.updateTerm(undefined, this.term.id, new UpdateTermCommand(body))
      : this.client.createTerm(undefined, this.year.id, new CreateTermCommand(body));
    this.saving.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.toast.success($localize`:@@academicCalendar.termSaved:Term saved.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
