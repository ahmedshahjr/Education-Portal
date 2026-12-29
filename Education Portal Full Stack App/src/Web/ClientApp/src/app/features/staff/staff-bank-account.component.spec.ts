import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { AccessRight, API_BASE_URL, StaffProfileDto } from '../../web-api-client';
import { StaffBankAccountComponent } from './staff-bank-account.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const changesUrl = '/api/StaffProfiles/staff-3/iban-changes';

const setup = async (allowed: (right: AccessRight) => boolean, changes: unknown[] = []) => {
  TestBed.configureTestingModule({
    imports: [StaffBankAccountComponent],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: RightsService, useValue: { can: (_: unknown, right: AccessRight) => allowed(right) } },
    ],
  });
  const fixture = TestBed.createComponent(StaffBankAccountComponent);
  fixture.componentRef.setInput('profile', new StaffProfileDto({ id: 'staff-3', regionalStaffIdLast4: '1234', ibanLast4: '0000' }));
  const http = TestBed.inject(HttpTestingController);
  const element = fixture.nativeElement as HTMLElement;
  fixture.detectChanges();
  http.expectOne(changesUrl).flush(json(changes));
  // The blob body is read asynchronously, so wait for the rows before the test starts.
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.querySelectorAll('li').length).toBe(changes.length);
  });
  return { fixture, http, element };
};

const button = (element: HTMLElement, label: string) =>
  [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === label);

const type = (element: HTMLElement, index: number, value: string) => {
  const input = element.querySelectorAll('input')[index]!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
  input.dispatchEvent(new Event('blur'));
};

const submit = (element: HTMLElement) => element.querySelector('form')!.dispatchEvent(new Event('submit'));

describe('StaffBankAccountComponent', () => {
  it('refuses an invalid IBAN before any request is sent, and sends a valid one for approval', async () => {
    const { fixture, http, element } = await setup(() => true);

    type(element, 1, 'DE00 1234');
    submit(element);
    fixture.detectChanges();
    expect(element.textContent).toContain('Enter a valid IBAN');
    http.expectNone((r) => r.url === '/api/StaffProfiles/staff-3/secure-details');

    type(element, 0, 'EMP-77');
    type(element, 1, 'GB82 WEST 1234 5698 7654 32');
    submit(element);
    const request = http.expectOne('/api/StaffProfiles/staff-3/secure-details');
    expect(JSON.parse(request.request.body as string)).toEqual({
      id: 'staff-3',
      regionalStaffId: 'EMP-77',
      iban: 'GB82 WEST 1234 5698 7654 32',
    });
    request.flush(null);
  });

  it('approves a pending change and reloads the list', async () => {
    const { fixture, http, element } = await setup(
      () => true,
      [{ id: 'chg-1', ibanLast4: '5432', status: 'Pending', requestedAt: '2026-12-20T10:00:00Z' }],
    );
    expect(element.textContent).toContain('Waiting for approval');

    button(element, 'Approve')!.click();
    const request = http.expectOne('/api/StaffProfiles/iban-changes/chg-1/decision');
    expect(JSON.parse(request.request.body as string)).toEqual({ changeId: 'chg-1', approve: true });
    request.flush(null);

    await vi.waitFor(() => http.expectOne(changesUrl).flush(json([])));
    fixture.detectChanges();
  });

  it('shows the server message when the requester tries to decide their own change', async () => {
    const { fixture, http, element } = await setup(
      () => true,
      [{ id: 'chg-1', ibanLast4: '5432', status: 'Pending', requestedAt: '2026-12-20T10:00:00Z' }],
    );

    button(element, 'Reject')!.click();
    http
      .expectOne('/api/StaffProfiles/iban-changes/chg-1/decision')
      .flush(json({ errors: { changeId: ['Another person must decide your own request.'] } }), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Another person must decide your own request.');
    });
  });

  it('reveals a masked value on request', async () => {
    const { fixture, http, element } = await setup(() => true);
    expect(element.textContent).not.toContain('GB82');

    button(element, 'Show bank account')!.click();
    const request = http.expectOne('/api/StaffProfiles/staff-3/unmask');
    expect(JSON.parse(request.request.body as string)).toEqual({ id: 'staff-3', field: 'Iban' });
    request.flush(json('GB82WEST12345698765432'));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('GB82WEST12345698765432');
    });
  });

  it('offers no reveal, decision or form to a viewer', async () => {
    const { element } = await setup(
      (right) => right === AccessRight.View,
      [{ id: 'chg-1', ibanLast4: '5432', status: 'Pending', requestedAt: '2026-12-20T10:00:00Z' }],
    );

    expect(element.textContent).toContain('5432');
    expect(element.querySelector('button')).toBeNull();
    expect(element.querySelector('form')).toBeNull();
  });
});
