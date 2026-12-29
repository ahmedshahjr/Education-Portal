import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { resetForm } from '../../shared/forms/reset-form';
import { submitChange } from '../../shared/forms/submit-change';
import { ToastService } from '../../shared/services/toast.service';
import { LibraryClient, LibraryCopyStatus, WriteOffLibraryCopyCommand, WriteOffLibraryLoanCommand } from '../../web-api-client';
import { BARCODE_MAX_LENGTH, REASON_MAX_LENGTH, copyStatusLabel } from './library.logic';

/** Writes copies off (EDP-67): a loan the borrower lost, or a copy on the shelf that is lost or damaged. */
@Component({
  selector: 'app-library-write-off-forms',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './library-write-off-forms.component.html',
  styleUrl: './library.page.css',
})
export class LibraryWriteOffFormsComponent {
  private readonly library = inject(LibraryClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  protected readonly saving = signal(false);

  /** The campus whose library is worked on. */
  readonly campusId = input.required<string>();
  /** The catalogue changed: whoever lists it must read it again. */
  readonly changed = output<void>();

  /** The form that closes a loan whose copy the borrower reported lost. The reason is mandatory, so a blank one is refused. */
  readonly lostForm = this.formBuilder.nonNullable.group({
    barcode: ['', [Validators.required, Validators.maxLength(BARCODE_MAX_LENGTH)]],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(REASON_MAX_LENGTH)]],
  });

  /** The form that writes off a copy on the shelf as lost or damaged. A copy on loan is closed with the lost-loan form instead. */
  readonly copyWriteOffForm = this.formBuilder.nonNullable.group({
    barcode: ['', [Validators.required, Validators.maxLength(BARCODE_MAX_LENGTH)]],
    status: [LibraryCopyStatus.Damaged, Validators.required],
    reason: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(REASON_MAX_LENGTH)]],
  });

  protected readonly writeOffStatuses = [LibraryCopyStatus.Damaged, LibraryCopyStatus.Lost];
  protected readonly copyStatusLabel = copyStatusLabel;
  protected readonly maxBarcode = BARCODE_MAX_LENGTH;
  protected readonly maxReason = REASON_MAX_LENGTH;

  closeLostLoan(formDirective?: FormGroupDirective): void {
    if (this.lostForm.invalid) {
      this.lostForm.markAllAsTouched();
      return;
    }

    const value = this.lostForm.getRawValue();
    submitChange(this.library.writeOffLoan(new WriteOffLibraryLoanCommand({ campusId: this.campusId(), barcode: value.barcode, reason: value.reason })), {
      saving: this.saving,
      toast: this.toast,
      success: (charge) => $localize`:@@library.lostClosed:The copy is written off. A charge of ${charge}:charge: is raised.`,
      done: () => {
        resetForm(this.lostForm, formDirective, { barcode: '', reason: '' });
        this.changed.emit();
      },
    });
  }

  writeOffCopy(formDirective?: FormGroupDirective): void {
    if (this.copyWriteOffForm.invalid) {
      this.copyWriteOffForm.markAllAsTouched();
      return;
    }

    const value = this.copyWriteOffForm.getRawValue();
    submitChange(this.library.writeOff(new WriteOffLibraryCopyCommand({ campusId: this.campusId(), barcode: value.barcode, status: value.status, reason: value.reason })), {
      saving: this.saving,
      toast: this.toast,
      success: $localize`:@@library.copyWrittenOff:The copy is written off.`,
      done: () => {
        resetForm(this.copyWriteOffForm, formDirective, { barcode: '', status: LibraryCopyStatus.Damaged, reason: '' });
        this.changed.emit();
      },
    });
  }
}
