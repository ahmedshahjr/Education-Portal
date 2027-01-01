import { inject, Injectable } from '@angular/core';
import { MatSnackBar, MatSnackBarConfig } from '@angular/material/snack-bar';
import { problemMessages } from '../../core/http/problem-details';

/** How long a toast stays on screen (UI-2.7: 5s with dismiss action). */
export const TOAST_DURATION_MS = 5000;

export type ToastTone = 'success' | 'error' | 'warning' | 'info';

/** One place for semantic snackbars, duration, dismiss action, and RTL-aware placement. */
@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly snackBar = inject(MatSnackBar);

  private config(tone: ToastTone): MatSnackBarConfig {
    return {
      duration: TOAST_DURATION_MS,
      horizontalPosition: 'end',
      verticalPosition: 'bottom',
      panelClass: ['mm-toast', `mm-toast--${tone}`],
    };
  }

  private dismissLabel(): string {
    return $localize`:@@common.dismiss:Dismiss`;
  }

  /** Shows a success message. The text must already be translated by the caller. */
  success(message: string): void {
    this.snackBar.open(message, this.dismissLabel(), this.config('success'));
  }

  /** Shows an already translated message as it is, or else the first problem message of a failed request. */
  error(problem: unknown): void {
    const message = typeof problem === 'string' ? problem : problemMessages(problem)[0];
    this.snackBar.open(message, this.dismissLabel(), this.config('error'));
  }

  /** Shows a warning message. The text must already be translated by the caller. */
  warning(message: string): void {
    this.snackBar.open(message, this.dismissLabel(), this.config('warning'));
  }

  /** Shows an informational message. The text must already be translated by the caller. */
  info(message: string): void {
    this.snackBar.open(message, this.dismissLabel(), this.config('info'));
  }
}
