import { TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it } from 'vitest';
import { ConnectivityService } from './connectivity.service';

describe('ConnectivityService', () => {
  let service: ConnectivityService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(ConnectivityService);
  });

  it('shows the banner when the browser goes offline and clears it when online returns', () => {
    window.dispatchEvent(new Event('offline'));
    expect(service.isOffline()).toBe(true);
    expect(service.showBanner()).toBe(true);

    const before = service.retryTick();
    window.dispatchEvent(new Event('online'));
    expect(service.isOffline()).toBe(false);
    expect(service.showBanner()).toBe(false);
    expect(service.retryTick()).toBe(before + 1);
  });

  it('shows the banner when a request cannot reach the server and clears it on success or retry', () => {
    service.markUnreachable();
    expect(service.serverUnreachable()).toBe(true);
    expect(service.showBanner()).toBe(true);

    const before = service.retryTick();
    service.retry();
    expect(service.serverUnreachable()).toBe(false);
    expect(service.retryTick()).toBe(before + 1);

    service.markUnreachable();
    service.markReachable();
    expect(service.showBanner()).toBe(false);
  });
});
