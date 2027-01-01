import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core';

/**
 * Tracks browser connectivity and unreachable-server errors so the shell can show a plain offline banner with a Retry
 * button instead of leaving screens stuck or blank (UI-1.1).
 */
@Injectable({ providedIn: 'root' })
export class ConnectivityService {
  private readonly destroyRef = inject(DestroyRef);

  private readonly offline = signal<boolean>(typeof navigator !== 'undefined' && navigator.onLine === false);
  private readonly unreachable = signal(false);
  private readonly retries = signal(0);

  /** True when the browser reports no network connection. */
  readonly isOffline = this.offline.asReadonly();

  /** True when the last API call could not reach the server (HTTP status 0). */
  readonly serverUnreachable = this.unreachable.asReadonly();

  /** True whenever the offline or unreachable banner should be shown. */
  readonly showBanner = computed(() => this.offline() || this.unreachable());

  /** Incremented each time the visitor clicks Retry, so widgets that failed can re-fetch cleanly. */
  readonly retryTick = this.retries.asReadonly();

  constructor() {
    if (typeof window !== 'undefined') {
      const onOnline = () => {
        this.offline.set(false);
        this.unreachable.set(false);
        this.retries.update((n) => n + 1);
      };
      const onOffline = () => {
        this.offline.set(true);
      };
      window.addEventListener('online', onOnline);
      window.addEventListener('offline', onOffline);
      this.destroyRef.onDestroy(() => {
        window.removeEventListener('online', onOnline);
        window.removeEventListener('offline', onOffline);
      });
    }
  }

  /** Called by the HTTP interceptor when a request fails before reaching the server (status 0). */
  markUnreachable(): void {
    if (typeof navigator !== 'undefined' && navigator.onLine === false) {
      this.offline.set(true);
    } else {
      this.unreachable.set(true);
    }
  }

  /** Called by the HTTP interceptor when any API response arrives, clearing any stale unreachable notice. */
  markReachable(): void {
    this.offline.set(false);
    this.unreachable.set(false);
  }

  /** Checks current browser status, clears a transient unreachable flag, and triggers listeners to retry. */
  retry(): void {
    const isNowOffline = typeof navigator !== 'undefined' && navigator.onLine === false;
    this.offline.set(isNowOffline);
    if (!isNowOffline) {
      this.unreachable.set(false);
    }
    this.retries.update((n) => n + 1);
  }
}
