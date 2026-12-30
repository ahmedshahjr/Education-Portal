import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { map, Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { LibraryClient, ReturnLibraryLoanCommand, SettleLibraryFineCommand } from '../../web-api-client';
import { BARCODE_MAX_LENGTH, requiredText } from './library.logic';

export interface LoanBarcodeData {
  readonly kind: 'return' | 'settleFine';
  readonly campusId: string;
  /** The copy of the chosen loan; empty when the barcode is scanned or typed. */
  readonly barcode: string;
}

/** The counter of the library (EDP-67): takes a copy back, or records a paid overdue fine, by the barcode of the copy. */
@Component({
  selector: 'app-loan-barcode-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './loan-barcode.dialog.html',
})
export class LoanBarcodeDialog {
  private readonly data = inject<LoanBarcodeData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<LoanBarcodeDialog, boolean>>(MatDialogRef);
  private readonly library = inject(LibraryClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly texts =
    this.data.kind === 'return'
      ? { heading: $localize`:@@library.returnHeading:Take a copy back`, save: $localize`:@@library.return:Return` }
      : { heading: $localize`:@@library.settleHeading:Pay an overdue fine`, save: $localize`:@@library.settle:Mark fine as paid` };
  protected readonly maxBarcode = BARCODE_MAX_LENGTH;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({ barcode: [this.data.barcode, requiredText(BARCODE_MAX_LENGTH)] });

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    this.send(this.form.getRawValue().barcode.trim()).subscribe({
      next: (done) => {
        this.toast.success(done);
        this.dialogRef.close(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  /** Sends the barcode and answers with the message for the user. */
  private send(barcode: string): Observable<string> {
    const { campusId, kind } = this.data;
    if (kind === 'settleFine') {
      return this.library
        .settleFine(new SettleLibraryFineCommand({ campusId, barcode }))
        .pipe(map((amount) => $localize`:@@library.fineSettled:The fine of ${amount}:amount: is paid.`));
    }
    return this.library
      .returnLoan(new ReturnLibraryLoanCommand({ campusId, barcode }))
      .pipe(map((fine) => (fine > 0 ? $localize`:@@library.returnedFine:The copy is back. A fine of ${fine}:fine: is charged.` : $localize`:@@library.returned:The copy is back.`)));
  }
}
