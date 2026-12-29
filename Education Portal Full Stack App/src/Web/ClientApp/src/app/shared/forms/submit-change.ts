import { WritableSignal } from '@angular/core';
import { Observable } from 'rxjs';
import { ToastService } from '../services/toast.service';

/** What happens around one saved change: the busy flag, the message on success and the problem on failure. */
export interface PendingChange<T> {
  saving: WritableSignal<boolean>;
  toast: ToastService;
  success: string | ((result: T) => string);
  done: () => void;
}

export function submitChange<T>(request: Observable<T>, change: PendingChange<T>): void {
  change.saving.set(true);
  request.subscribe({
    next: (result) => {
      change.saving.set(false);
      change.toast.success(typeof change.success === 'string' ? change.success : change.success(result));
      change.done();
    },
    error: (error: unknown) => {
      change.saving.set(false);
      change.toast.error(error);
    },
  });
}
