import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { AssignSubstituteCommand, ISubstitutionPeriodDto, SubstituteCandidateDto, SubstitutesClient } from '../../web-api-client';
import { apiDateToKey } from '../data-locks/data-locks.logic';
import { SubstitutesApi } from './substitutes.api';
import { lessonName, localDateFromKey } from './substitutes.logic';

/** Chooses a free, eligible teacher to cover a lesson on its date. Closes with true when the teacher is assigned. */
@Component({
  selector: 'app-assign-substitute-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './assign-substitute.dialog.html',
})
export class AssignSubstituteDialog {
  protected readonly lesson = inject<ISubstitutionPeriodDto>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<AssignSubstituteDialog, boolean>>(MatDialogRef);
  private readonly client = inject(SubstitutesClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly lessonName = lessonName;
  /** The teachers who are free at this time, or null while they are read. */
  protected readonly candidates = signal<readonly SubstituteCandidateDto[] | null>(null);
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({ substituteId: ['', Validators.required] });

  constructor() {
    inject(SubstitutesApi)
      .candidates(this.lesson.slotId, this.lesson.date)
      .subscribe({
        next: (candidates) => this.candidates.set(candidates),
        error: (error: unknown) => this.errors.set(problemMessages(error)),
      });
  }

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const command = new AssignSubstituteCommand({
      slotId: this.lesson.slotId,
      date: localDateFromKey(apiDateToKey(this.lesson.date)),
      substituteId: this.form.getRawValue().substituteId,
    });
    const request = this.client.assign(command);
    this.saving.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.toast.success($localize`:@@substitutes.assigned:Substitute assigned.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
