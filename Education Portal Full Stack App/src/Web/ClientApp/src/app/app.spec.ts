import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { beforeEach, describe, expect, it } from 'vitest';
import { App } from './app';
import { ConnectivityService } from './core/http/connectivity.service';

describe('App', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([])],
    });
  });

  it('shows the offline banner with a Retry button and clears it on Retry when reachable', () => {
    const fixture = TestBed.createComponent(App);
    const connectivity = TestBed.inject(ConnectivityService);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.mm-connectivity-banner')).toBeNull();

    connectivity.markUnreachable();
    fixture.detectChanges();

    const banner = el.querySelector('.mm-connectivity-banner');
    expect(banner).not.toBeNull();
    expect(banner?.textContent).toContain('Could not reach the server');

    const retryBtn = el.querySelector<HTMLButtonElement>('.mm-connectivity-banner__retry');
    expect(retryBtn).not.toBeNull();
    retryBtn!.click();
    fixture.detectChanges();

    expect(el.querySelector('.mm-connectivity-banner')).toBeNull();
  });
});
