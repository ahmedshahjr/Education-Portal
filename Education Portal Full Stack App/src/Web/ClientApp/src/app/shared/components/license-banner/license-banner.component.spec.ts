import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { API_BASE_URL } from '../../../web-api-client';
import { LicenseBannerComponent } from './license-banner.component';

// The generated client reads each response body as a Blob, which completes over several macrotasks.
const settle = async () => {
  for (let i = 0; i < 5; i++) {
    await new Promise((resolve) => setTimeout(resolve));
  }
};

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

function setup(): { fixture: ComponentFixture<LicenseBannerComponent>; http: HttpTestingController } {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(LicenseBannerComponent);
  return { fixture, http: TestBed.inject(HttpTestingController) };
}

async function answer(fixture: ComponentFixture<LicenseBannerComponent>, http: HttpTestingController, body: unknown, status = 200) {
  fixture.detectChanges();
  http.expectOne((request) => request.url.endsWith('/api/Licensing/status')).flush(json(body), {
    status,
    statusText: status === 200 ? 'OK' : 'Error',
  });
  await settle();
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('LicenseBannerComponent (integration)', () => {
  it('shows the read-only notice while the school is restricted', async () => {
    const { fixture, http } = setup();

    const element = await answer(fixture, http, { isRestricted: true, status: 'Expired' });

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('read-only mode');
  });

  it('shows nothing for a school that is not restricted', async () => {
    const { fixture, http } = setup();

    const element = await answer(fixture, http, { isRestricted: false, status: 'Active' });

    expect(element.querySelector('[role="alert"]')).toBeNull();
  });

  it('shows nothing when the status cannot be read, as for the master tenant', async () => {
    const { fixture, http } = setup();

    const element = await answer(fixture, http, {}, 404);

    expect(element.querySelector('[role="alert"]')).toBeNull();
  });
});
