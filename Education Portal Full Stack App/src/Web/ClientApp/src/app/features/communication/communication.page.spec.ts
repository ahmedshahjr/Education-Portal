import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL, EventAudience } from '../../web-api-client';
import { CommunicationPage } from './communication.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

async function render() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(CommunicationPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http
    .expectOne((r) => r.url.startsWith('/api/DeliveryLogs'))
    .flush(
      blob([
        { id: 'l1', subject: 'Exam week', channel: 'Email', status: 'DeadLetter', attempts: 3, created: '2026-12-01T08:00:00Z', sentAt: null, lastError: 'InvalidOperationException' },
        { id: 'l2', subject: 'Sports day', channel: 'WhatsApp', deliveredVia: 'Sms', status: 'Sent', attempts: 1, created: '2026-12-02T08:00:00Z', sentAt: '2026-12-02T08:01:00Z', lastError: null },
      ])
    );
  http.expectOne((r) => r.url.startsWith('/api/Broadcasts/recipient-count')).flush(blob(3));
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(async () => {
    await fixture.whenStable();
    fixture.detectChanges();
    expect(element.textContent).toContain('Exam week');
  });
  return { fixture, http, element };
}

describe('CommunicationPage', () => {
  it('lists the delivery log with the status of each message', async () => {
    const { element } = await render();

    const text = element.textContent ?? '';
    expect(text).toContain('Sports day');
    expect(text).toContain('Sent');
    expect(text).toContain('SMS');
    expect(text).toContain('Failed');
  });

  it('offers a retry only for a failed message', async () => {
    const { element } = await render();

    const retry = [...element.querySelectorAll('button')].filter((b) => b.textContent?.trim() === 'Retry');
    expect(retry).toHaveLength(1);
  });

  it('refuses an empty subject before any request is sent', async () => {
    const { fixture, http } = await render();

    const host = fixture.componentInstance as unknown as { form: { controls: { title: { setValue(v: string): void } } }; send(): void };
    host.send();
    fixture.detectChanges();

    expect(http.match((r) => r.url.startsWith('/api/Broadcasts'))).toHaveLength(0);
  });

  it('sends a broadcast and reloads the log', async () => {
    const { fixture, http } = await render();
    http.match((r) => r.url.startsWith('/api/DeliveryLogs')).forEach((r) => r.flush(blob([])));

    const host = fixture.componentInstance as unknown as { form: { setValue(v: unknown): void }; send(): void };
    host.form.setValue({ title: 'Exam week', body: 'Exams start on Monday.', audience: 'All' });
    host.send();

    const send = http.expectOne((r) => r.url === '/api/Broadcasts');
    expect(send.request.method).toBe('POST');
    expect(JSON.parse(send.request.body as string)).toEqual({ title: 'Exam week', body: 'Exams start on Monday.', audience: 'All' });
    send.flush(blob(1));
    // The response is read asynchronously, so the reload is waited for.
    await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/DeliveryLogs')).flush(blob([])));
  });

  it('shows how many people the chosen audience reaches, and recounts when the audience changes', async () => {
    const { fixture, http, element } = await render();
    expect(element.textContent).toContain('This reaches 3 people.');

    fixture.componentInstance.form.controls.audience.setValue(EventAudience.Parents);
    const count = http.expectOne((r) => r.url.startsWith('/api/Broadcasts/recipient-count'));
    expect(count.request.urlWithParams).toContain('audience=Parents');
    count.flush(blob(12));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('This reaches 12 people.');
    });
  });
});
