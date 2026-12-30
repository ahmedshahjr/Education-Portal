import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { answerYes, closeDialogs } from '../../shared/testing/confirm-question';
import { openedDialog } from '../../shared/testing/render-dialog';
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

afterEach(closeDialogs);

describe('StaffBankAccountComponent', () => {
  it('sends a new bank account from the dialog, then reads the changes again', async () => {
    const { fixture, http, element } = await setup(() => true);
    const changed = vi.fn();
    fixture.componentInstance.changed.subscribe(changed);
    expect(element.querySelector('form')).toBeNull();

    button(element, 'Change ID or bank account')!.click();
    const dialog = await openedDialog('app-staff-secure-details-dialog');
    const iban = dialog.querySelector<HTMLInputElement>('input[formcontrolname="iban"]')!;
    iban.value = 'GB82 WEST 1234 5698 7654 32';
    iban.dispatchEvent(new Event('input'));
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    http.expectOne('/api/StaffProfiles/staff-3/secure-details').flush(null);
    await vi.waitFor(() => http.expectOne(changesUrl).flush(json([])));
    expect(changed).toHaveBeenCalledOnce();
  });

  it('approves a pending change and reloads the list', async () => {
    const { fixture, http, element } = await setup(
      () => true,
      [{ id: 'chg-1', ibanLast4: '5432', status: 'Pending', requestedAt: '2026-12-20T10:00:00Z' }],
    );
    expect(element.textContent).toContain('Waiting for approval');

    button(element, 'Approve')!.click();
    http.expectNone('/api/StaffProfiles/iban-changes/chg-1/decision');
    await answerYes('•••• 5432');
    const request = await vi.waitFor(() => http.expectOne('/api/StaffProfiles/iban-changes/chg-1/decision'));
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
    await answerYes('•••• 5432');
    (await vi.waitFor(() => http.expectOne('/api/StaffProfiles/iban-changes/chg-1/decision')))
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
