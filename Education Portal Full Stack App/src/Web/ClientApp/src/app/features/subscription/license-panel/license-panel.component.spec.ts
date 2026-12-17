import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { API_BASE_URL } from '../../../web-api-client';
import { LicensePanelComponent } from './license-panel.component';

// The generated client reads each response body as a Blob, which completes over several macrotasks.
const settle = async () => {
  for (let i = 0; i < 5; i++) {
    await new Promise((resolve) => setTimeout(resolve));
  }
};

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

function setup(): { fixture: ComponentFixture<LicensePanelComponent>; http: HttpTestingController } {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(LicensePanelComponent);
  return { fixture, http: TestBed.inject(HttpTestingController) };
}

async function loadWith(fixture: ComponentFixture<LicensePanelComponent>, http: HttpTestingController, body: unknown) {
  fixture.detectChanges();
  http.expectOne((request) => request.url.endsWith('/api/Licensing/status')).flush(json(body), { status: 200, statusText: 'OK' });
  await settle();
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('LicensePanelComponent (integration)', () => {
  it('shows the restriction and the upload form for an offline school with no lease', async () => {
    const { fixture, http } = setup();

    const element = await loadWith(fixture, http, { offlineDeployment: true, status: 'Missing', isRestricted: true, lease: null });

    expect(element.querySelector('[data-testid="license-status"]')?.textContent).toContain('no lease uploaded');
    expect(element.querySelector('form')).not.toBeNull();
  });

  it('shows the lease in force with its number and modules', async () => {
    const { fixture, http } = setup();

    const element = await loadWith(fixture, http, {
      offlineDeployment: true,
      status: 'Active',
      isRestricted: false,
      lease: {
        sequenceNumber: 4,
        keyId: 'k1',
        countryPackCode: 'PK',
        entitledModules: ['Students', 'Staff'],
        issuedUtc: '2026-12-01T00:00:00Z',
        expiresUtc: '2027-12-01T00:00:00Z',
      },
    });

    expect(element.textContent).toContain('Students, Staff');
    expect(element.textContent).toContain('4');
  });

  it('hides the upload form for a cloud school', async () => {
    const { fixture, http } = setup();

    const element = await loadWith(fixture, http, { offlineDeployment: false, status: 'NotRequired', isRestricted: false, lease: null });

    expect(element.querySelector('form')).toBeNull();
  });

  it('refuses to send an empty lease, with no request made', async () => {
    const { fixture, http } = setup();
    await loadWith(fixture, http, { offlineDeployment: true, status: 'Missing', isRestricted: true, lease: null });

    fixture.componentInstance['upload']();

    expect(fixture.componentInstance['form'].invalid).toBe(true);
    http.verify();
  });
});
