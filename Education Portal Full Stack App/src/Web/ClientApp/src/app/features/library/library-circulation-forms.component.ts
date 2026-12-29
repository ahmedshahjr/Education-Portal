import { ChangeDetectionStrategy, Component, inject, effect, untracked, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormGroupDirective, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { resetForm } from '../../shared/forms/reset-form';
import { submitChange } from '../../shared/forms/submit-change';
import { ToastService } from '../../shared/services/toast.service';
import { IssueLibraryLoanCommand, LibraryBorrowerDto, LibraryBorrowerType, LibraryClient, ReturnLibraryLoanCommand, SettleLibraryFineCommand } from '../../web-api-client';
import { BARCODE_MAX_LENGTH, borrowerTypeLabel } from './library.logic';

/** The counter of the library (EDP-67): lends a copy, takes one back and records a paid overdue fine. */
@Component({
  selector: 'app-library-circulation-forms',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './library-circulation-forms.component.html',
  styleUrl: './library.page.css',
})
export class LibraryCirculationFormsComponent {
  private readonly library = inject(LibraryClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  protected readonly saving = signal(false);

  /** The campus whose library is worked on. */
  readonly campusId = input.required<string>();
  /** The catalogue changed: whoever lists it must read it again. */
  readonly changed = output<void>();

  /** The people the lending form offers: the students or the staff of the campus. Null until the list is loaded. */
  readonly borrowers = signal<readonly LibraryBorrowerDto[] | null>(null);

  readonly issueForm = this.formBuilder.nonNullable.group({
    barcode: ['', [Validators.required, Validators.maxLength(BARCODE_MAX_LENGTH)]],
    borrowerId: ['', Validators.required],
    borrowerType: [LibraryBorrowerType.Student, Validators.required],
  });

  readonly returnForm = this.formBuilder.nonNullable.group({
    barcode: ['', [Validators.required, Validators.maxLength(BARCODE_MAX_LENGTH)]],
  });

  /** The counter form: the barcode of a returned copy whose overdue fine is paid now. */
  readonly settleForm = this.formBuilder.nonNullable.group({
    barcode: ['', [Validators.required, Validators.maxLength(BARCODE_MAX_LENGTH)]],
  });

  protected readonly maxBarcode = BARCODE_MAX_LENGTH;
  protected readonly borrowerTypes = [LibraryBorrowerType.Student, LibraryBorrowerType.Staff];
  protected readonly borrowerTypeLabel = borrowerTypeLabel;

  constructor() {
    this.issueForm.controls.borrowerType.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.clearBorrowers());
    // The people of another campus must not stay on offer.
    effect(() => {
      this.campusId();
      untracked(() => this.clearBorrowers());
    });
  }

  /** Loads the borrowers when the list is opened, so it is only asked for by someone who is lending. */
  loadBorrowers(): void {
    const campus = this.campusId();
    const type = this.issueForm.controls.borrowerType.value;
    this.library.getBorrowers(campus, type).subscribe({
      next: (people) => {
        // An answer for a campus or borrower type that is no longer chosen is dropped.
        if (campus === this.campusId() && type === this.issueForm.controls.borrowerType.value) {
          this.borrowers.set(people);
        }
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }

  private clearBorrowers(): void {
    this.borrowers.set(null);
    this.issueForm.controls.borrowerId.setValue('');
  }

  issue(formDirective?: FormGroupDirective): void {
    if (this.issueForm.invalid) {
      this.issueForm.markAllAsTouched();
      return;
    }

    const value = this.issueForm.getRawValue();
    submitChange(this.library.issueLoan(new IssueLibraryLoanCommand({ campusId: this.campusId(), barcode: value.barcode, borrowerId: value.borrowerId, borrowerType: value.borrowerType })), {
      saving: this.saving,
      toast: this.toast,
      success: $localize`:@@library.issuedLoan:The copy is lent.`,
      done: () => {
        resetForm(this.issueForm, formDirective, { barcode: '', borrowerId: '', borrowerType: LibraryBorrowerType.Student });
        this.changed.emit();
      },
    });
  }

  returnCopy(formDirective?: FormGroupDirective): void {
    if (this.returnForm.invalid) {
      this.returnForm.markAllAsTouched();
      return;
    }

    submitChange(this.library.returnLoan(new ReturnLibraryLoanCommand({ campusId: this.campusId(), barcode: this.returnForm.getRawValue().barcode })), {
      saving: this.saving,
      toast: this.toast,
      success: (fine) => fine > 0 ? $localize`:@@library.returnedFine:The copy is back. A fine of ${fine}:fine: is charged.` : $localize`:@@library.returned:The copy is back.`,
      done: () => {
        resetForm(this.returnForm, formDirective, { barcode: '' });
        this.changed.emit();
      },
    });
  }

  settleFine(formDirective?: FormGroupDirective): void {
    if (this.settleForm.invalid) {
      this.settleForm.markAllAsTouched();
      return;
    }

    submitChange(this.library.settleFine(new SettleLibraryFineCommand({ campusId: this.campusId(), barcode: this.settleForm.getRawValue().barcode })), {
      saving: this.saving,
      toast: this.toast,
      success: (amount) => $localize`:@@library.fineSettled:The fine of ${amount}:amount: is paid.`,
      done: () => {
        resetForm(this.settleForm, formDirective, { barcode: '' });
        this.changed.emit();
      },
    });
  }
}
