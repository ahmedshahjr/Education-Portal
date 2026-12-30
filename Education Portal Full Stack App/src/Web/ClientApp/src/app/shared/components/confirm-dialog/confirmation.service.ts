import { inject, Injectable } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { map, Observable } from 'rxjs';
import { ConfirmDialogComponent, ConfirmDialogData } from './confirm-dialog.component';

/** Opens the confirm step. It is announced as an alert and starts on Cancel, so pressing Enter by habit deletes nothing. */
@Injectable({ providedIn: 'root' })
export class ConfirmationService {
  private readonly dialog = inject(MatDialog);

  /** Emits once, true only when the user confirms; Cancel, Escape and a click outside are all false. */
  ask(data: ConfirmDialogData): Observable<boolean> {
    return this.dialog
      .open<ConfirmDialogComponent, ConfirmDialogData, boolean>(ConfirmDialogComponent, { data, width: '460px', role: 'alertdialog', autoFocus: '.mm-confirm__cancel' })
      .afterClosed()
      .pipe(map((confirmed) => confirmed === true));
  }
}
