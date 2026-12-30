import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { IssueLibraryLoanCommand, LibraryBorrowerDto, LibraryBorrowerType, LibraryClient } from '../../web-api-client';
import { BARCODE_MAX_LENGTH, borrowerTypeLabel, requiredText } from './library.logic';

/** Lends a copy to a student or a staff member of the campus (EDP-67). */
@Component({
  selector: 'app-lend-copy-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './lend-copy.dialog.html',
})
export class LendCopyDialog {
  private readonly data = inject<{ readonly campusId: string }>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<LendCopyDialog, boolean>>(MatDialogRef);
  private readonly library = inject(LibraryClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly borrowerTypes = [LibraryBorrowerType.Student, LibraryBorrowerType.Staff];
  protected readonly borrowerTypeLabel = borrowerTypeLabel;
  protected readonly maxBarcode = BARCODE_MAX_LENGTH;
  /** The students or the staff of the campus. Null until the list is loaded. */
  protected readonly borrowers = signal<readonly LibraryBorrowerDto[] | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    barcode: ['', requiredText(BARCODE_MAX_LENGTH)],
    borrowerType: [LibraryBorrowerType.Student as LibraryBorrowerType],
    borrowerId: ['', Validators.required],
  });

  constructor() {
    this.form.controls.borrowerType.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => {
      this.form.controls.borrowerId.setValue('');
      this.loadBorrowers();
    });
    this.loadBorrowers();
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const { barcode, borrowerId, borrowerType } = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.library.issueLoan(new IssueLibraryLoanCommand({ campusId: this.data.campusId, barcode: barcode.trim(), borrowerId, borrowerType })).subscribe({
      next: () => {
        this.toast.success($localize`:@@library.issuedLoan:The copy is lent.`);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  private loadBorrowers(): void {
    const type = this.form.controls.borrowerType.value;
    this.borrowers.set(null);
    this.library.getBorrowers(this.data.campusId, type).subscribe({
      next: (people) => {
        // An answer for a borrower type that is no longer chosen is dropped.
        if (type === this.form.controls.borrowerType.value) {
          this.borrowers.set(people);
        }
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }
}
