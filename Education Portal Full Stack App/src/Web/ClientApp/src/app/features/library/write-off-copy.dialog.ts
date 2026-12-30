import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { map, Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { LibraryClient, LibraryCopyStatus, WriteOffLibraryCopyCommand, WriteOffLibraryLoanCommand } from '../../web-api-client';
import { copyStatusLabel, REASON_MAX_LENGTH, requiredText } from './library.logic';

export interface WriteOffCopyData {
  readonly campusId: string;
  readonly barcode: string;
  /** A copy on loan is lost by its borrower, who is charged for it. A copy on the shelf is lost or damaged. */
  readonly onLoan: boolean;
}

/** Writes a copy off with a reason (EDP-67): one the borrower lost, or one on the shelf. */
@Component({
  selector: 'app-write-off-copy-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './write-off-copy.dialog.html',
})
export class WriteOffCopyDialog {
  protected readonly data = inject<WriteOffCopyData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<WriteOffCopyDialog, boolean>>(MatDialogRef);
  private readonly library = inject(LibraryClient);
  private readonly toast = inject(ToastService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly texts = this.data.onLoan
    ? { heading: $localize`:@@library.lostHeading:Close a lost loan`, save: $localize`:@@library.closeLost:Write off as lost` }
    : { heading: $localize`:@@library.writeOffHeading:Write off a copy on the shelf`, save: $localize`:@@library.writeOffSubmit:Write off` };
  protected readonly statuses = [LibraryCopyStatus.Damaged, LibraryCopyStatus.Lost];
  protected readonly copyStatusLabel = copyStatusLabel;
  protected readonly maxReason = REASON_MAX_LENGTH;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    status: [LibraryCopyStatus.Damaged as LibraryCopyStatus],
    reason: ['', requiredText(REASON_MAX_LENGTH)],
  });

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    this.send().subscribe({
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

  /** Sends the write-off and answers with the message for the user. */
  private send(): Observable<string> {
    const { campusId, barcode, onLoan } = this.data;
    const { status, reason } = this.form.getRawValue();
    if (onLoan) {
      return this.library
        .writeOffLoan(new WriteOffLibraryLoanCommand({ campusId, barcode, reason: reason.trim() }))
        .pipe(map((charge) => $localize`:@@library.lostClosed:The copy is written off. A charge of ${charge}:charge: is raised.`));
    }
    return this.library
      .writeOff(new WriteOffLibraryCopyCommand({ campusId, barcode, status, reason: reason.trim() }))
      .pipe(map(() => $localize`:@@library.copyWrittenOff:The copy is written off.`));
  }
}
