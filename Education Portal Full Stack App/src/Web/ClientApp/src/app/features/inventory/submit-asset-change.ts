import { WritableSignal } from '@angular/core';
import { Observable } from 'rxjs';
import { ToastService } from '../../shared/services/toast.service';

/** What happens around one change to an asset: the busy flag, the message on success and the problem on failure. */
export interface AssetChange {
  saving: WritableSignal<boolean>;
  toast: ToastService;
  success: string;
  done: () => void;
}

export function submitAssetChange(request: Observable<unknown>, change: AssetChange): void {
  change.saving.set(true);
  request.subscribe({
    next: () => {
      change.saving.set(false);
      change.toast.success(change.success);
      change.done();
    },
    error: (error: unknown) => {
      change.saving.set(false);
      change.toast.error(error);
    },
  });
}
