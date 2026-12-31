import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { CampusDto, ExitClearancesClient, ExitType, StartExitClearanceCommand, UserDetailsDto } from '../../web-api-client';
import { exitTypeLabel } from './exit-clearances.logic';

/** The campuses and people to choose from, and the ones already chosen when the exit is started from the staff directory. */
export interface ExitStartData {
  readonly campuses: readonly CampusDto[];
  readonly staff: readonly UserDetailsDto[];
  readonly campusId: string;
  readonly staffId: string;
}

/** Opens the exit of a staff member (EDP-54). The departments then sign it off on the page. */
@Component({
  selector: 'app-exit-start-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exit-start.dialog.html',
})
export class ExitStartDialog {
  protected readonly data = inject<ExitStartData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<ExitStartDialog, boolean>>(MatDialogRef);
  private readonly exits = inject(ExitClearancesClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly types = [ExitType.Resignation, ExitType.Termination];
  protected readonly typeLabel = exitTypeLabel;
  protected readonly saving = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    campusId: [this.data.campusId, Validators.required],
    staffId: [this.data.staffId, Validators.required],
    type: [ExitType.Resignation, Validators.required],
    exitDate: [null as Date | null, Validators.required],
    reason: ['', [Validators.required, Validators.maxLength(500), Validators.pattern(/\S/)]],
  });

  protected save(): void {
    if (this.saving() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.errors.set([]);
    this.exits.start(new StartExitClearanceCommand({ ...value, exitDate: value.exitDate!, reason: value.reason.trim() })).subscribe({
      next: () => {
        this.toast.success($localize`:@@exitClearances.started:The exit clearance is open.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
