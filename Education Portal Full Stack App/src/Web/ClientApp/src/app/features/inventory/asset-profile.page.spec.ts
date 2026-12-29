import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { AssetProfilePage } from './asset-profile.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const laptop = {
  id: 'unit-1',
  campusId: 'campus-1',
  serialNumber: 'LAP-001',
  name: 'Laptop',
  category: 'IT',
  status: 'Available',
  holderId: null,
  holderName: null,
};

function render() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(AssetProfilePage);
  fixture.componentRef.setInput('id', 'unit-1');
  fixture.detectChanges();
  const http = TestBed.inject(HttpTestingController);
  const element = fixture.nativeElement as HTMLElement;
  return { fixture, http, element };
}

async function until(fixture: { detectChanges(): void }, check: () => void) {
  await vi.waitFor(() => {
    fixture.detectChanges();
    check();
  });
}

describe('AssetProfilePage', () => {
  it('shows the asset profile with cost and warranty, and a link back to the register', async () => {
    const { fixture, http, element } = render();

    http.expectOne('/api/Inventory/units/unit-1').flush(blob({ ...laptop, purchaseCost: 1200.5, purchasedOn: '2026-12-01', warrantyExpiresOn: '2027-12-01' }));

    await until(fixture, () => expect(element.textContent).toMatch(/1.?200\.50/));
    expect(element.querySelector('h1')?.textContent).toContain('Laptop');
    expect(element.querySelector('a[href="/inventory"]')).not.toBeNull();
  });

  it('does not show a missing cost as zero', async () => {
    const { fixture, http, element } = render();

    http.expectOne('/api/Inventory/units/unit-1').flush(blob({ ...laptop, purchaseCost: null }));

    await until(fixture, () => expect(element.textContent).toContain('Not recorded'));
    expect(element.textContent).not.toContain('0.00');
  });

  it('shows the custody timeline, with the holder and the return', async () => {
    const { fixture, http, element } = render();
    http.expectOne('/api/Inventory/units/unit-1').flush(blob(laptop));

    await vi.waitFor(() => {
      fixture.detectChanges();
      http.expectOne('/api/Inventory/units/unit-1/custody').flush(
        blob([
          { holderId: 'person-2', holderName: 'Ali Khan', issuedOn: '2026-12-10', issueCondition: 'Lens cap missing' },
          { holderId: 'person-1', holderName: 'Sara Ahmed', issuedOn: '2026-12-01', issueCondition: 'Good', returnedOn: '2026-12-05', returnCondition: 'Returned as handed over' },
        ]),
      );
    });

    await until(fixture, () => {
      expect(element.textContent).toContain('Still with the holder');
      expect(element.textContent).toContain('Returned as handed over');
    });
  });

  it('says why an asset the server refuses is not shown', async () => {
    const { fixture, http, element } = render();

    http.expectOne('/api/Inventory/units/unit-1').flush(new Blob(['{}']), { status: 403, statusText: 'Forbidden' });

    await until(fixture, () => expect(element.querySelector('[role="alert"]')?.textContent).toContain('permission'));
  });
});
