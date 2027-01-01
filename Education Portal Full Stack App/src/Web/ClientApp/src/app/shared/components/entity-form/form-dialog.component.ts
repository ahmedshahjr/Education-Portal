import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogConfig, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { filter, merge } from 'rxjs';
import { AppIconComponent } from '../app-icon/app-icon.component';
import { ConfirmationService } from '../confirm-dialog/confirmation.service';

/** The first field of the form, not the close button before it. */
const FIRST_FIELD = '.mm-form-grid :is(input, textarea, mat-select, button)';

/** How every small form opens. A click outside or Escape is handled by the frame, which protects unsaved changes. */
export const FORM_DIALOG: MatDialogConfig = { width: '600px', autoFocus: FIRST_FIELD, disableClose: true, panelClass: 'mm-form-dialog' };

/** Right-side (inline-end) drawer preset for 480px detail/edit panels on desktop; automatically becomes a bottom sheet below `md`. */
export const SIDE_DRAWER_DIALOG: MatDialogConfig = {
  width: '480px',
  maxWidth: '100vw',
  height: '100dvh',
  maxHeight: '100dvh',
  autoFocus: FIRST_FIELD,
  disableClose: true,
  panelClass: ['mm-form-dialog', 'mm-drawer-dialog'],
};

/**
 * The frame of every add or edit form that fits a dialog (ADR-024): a heading, the fields in two columns, Cancel and Save.
 * Put it inside the dialog's own `<form>` and open the dialog with `FORM_DIALOG` (or `SIDE_DRAWER_DIALOG`); Save submits that form.
 */
@Component({
  selector: 'app-form-dialog',
  imports: [MatDialogModule, MatButtonModule, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './form-dialog.component.html',
  styleUrl: './form-dialog.component.css',
})
export class FormDialogComponent {
  readonly heading = input.required<string>();
  readonly hint = input($localize`:@@form.requiredHint:Fields marked * are required.`);
  readonly form = input.required<AbstractControl>();
  readonly busy = input(false);
  /** The words on the button that sends the form, for a form that does more than save. */
  readonly saveLabel = input($localize`:@@form.save:Save`);
  /** The server's messages, already translated. */
  readonly errors = input<readonly string[]>([]);

  private readonly dialogRef = inject<MatDialogRef<unknown>>(MatDialogRef);
  private readonly confirmation = inject(ConfirmationService);
  private asking = false;

  constructor() {
    merge(this.dialogRef.backdropClick(), this.dialogRef.keydownEvents().pipe(filter((event) => event.key === 'Escape')))
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.close());
  }

  /** Closes without saving, after a question when something was typed. */
  protected close(): void {
    if (this.busy() || this.asking) {
      return;
    }
    if (!this.form().dirty) {
      this.dialogRef.close();
      return;
    }
    this.asking = true;
    this.confirmation.askToLeave().subscribe((leave) => {
      this.asking = false;
      if (leave) {
        this.dialogRef.close();
      }
    });
  }
}
