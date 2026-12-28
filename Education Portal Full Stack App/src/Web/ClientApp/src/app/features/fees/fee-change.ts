import { WritableSignal } from '@angular/core';
import { Observable } from 'rxjs';
import { ToastService } from '../../shared/services/toast.service';

/**
 * Sends one change from a fee screen: sets the busy flag, shows the result, and runs the follow-up on success. The server
 * checks the change; the screen only reports what it answered.
 */
export function sendFeeChange<T>(
  request: Observable<T>,
  busy: WritableSignal<boolean>,
  toast: ToastService,
  successMessage: string,
  onSuccess: () => void,
): void {
  busy.set(true);
  request.subscribe({
    next: () => {
      busy.set(false);
      toast.success(successMessage);
      onSuccess();
    },
    error: (error: unknown) => {
      busy.set(false);
      toast.error(error);
    },
  });
}
