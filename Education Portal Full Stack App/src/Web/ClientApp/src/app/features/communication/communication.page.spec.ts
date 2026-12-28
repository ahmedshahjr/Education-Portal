import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL, EventAudience, OutboxChannel } from '../../web-api-client';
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
      [
        {
          id: 'l1',
          subject: 'Exam week',
          channel: 'Email',
          status: 'DeadLetter',
          attempts: 3,
          created: '2026-12-01T08:00:00Z',
          sentAt: null,
          lastError: 'InvalidOperationException',
          campusId: 'c1',
          campusName: 'Main campus',
          nextAttemptAt: '2026-12-01T08:07:00Z',
          deadLetteredAt: '2026-12-01T08:07:00Z',
        },
        {
          id: 'l2',
          subject: 'Sports day',
          channel: 'WhatsApp',
          deliveredVia: 'Sms',
          status: 'Sent',
          attempts: 1,
          created: '2026-12-02T08:00:00Z',
          sentAt: '2026-12-02T08:01:00Z',
          lastError: null,
          campusId: null,
          campusName: null,
          nextAttemptAt: '2026-12-02T08:00:00Z',
          deadLetteredAt: null,
        },
      ]
    );
  http.expectOne((r) => r.url.startsWith('/api/Broadcasts/recipient-count')).flush(blob(3));
  http.expectOne((r) => r.method === 'GET' && r.url === '/api/Broadcasts').flush(blob(pastBroadcasts));
  http.expectOne((r) => r.method === 'GET' && r.url === '/api/Campuses').flush(blob([{ id: 'c1', name: 'Main campus' }]));
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(async () => {
    await fixture.whenStable();
    fixture.detectChanges();
    expect(element.textContent).toContain('Exam week');
    expect(element.textContent).toContain('This reaches 3 people.');
    expect(element.textContent).toContain('Sent 10 · Waiting 1');
  });
  return { fixture, http, element };
}

const pastBroadcasts = [
  {
    id: 'b1',
    title: 'Exam week',
    targetAudience: 'Parents',
    channels: ['InApp', 'Email'],
    recipients: 12,
    sentBy: 'admin@school1.local',
    sentAt: '2026-12-01T08:00:00Z',
    delivery: { sent: 10, pending: 1, failed: 1 },
  },
];

describe('CommunicationPage', () => {
  it('lists the delivery log with the status of each message', async () => {
    const { element } = await render();

    const text = element.textContent ?? '';
    expect(text).toContain('Sports day');
    expect(text).toContain('Sent');
    expect(text).toContain('SMS');
    expect(text).toContain('Dead letter');
  });

  it('shows the campus of each message, or School-wide when the message has none', async () => {
    const { element } = await render();

    const rows = [...element.querySelectorAll('tbody tr')];
    // 'Not sent yet' only appears in the delivery log, so it picks the log row (the broadcast list also shows the title).
    expect(rows.find((row) => row.textContent?.includes('Not sent yet'))?.textContent).toContain('Main campus');
    expect(rows.find((row) => row.textContent?.includes('Sports day'))?.textContent).toContain('School-wide');
  });

  it('opens the delivery details of a row with its timeline, and retries a dead letter from there', async () => {
    const { fixture, http, element } = await render();

    const row = [...element.querySelectorAll('tbody tr')].find((r) => r.textContent?.includes('Not sent yet')) as HTMLElement;
    (row.querySelector('td') as HTMLElement).click();
    fixture.detectChanges();

    const text = element.textContent ?? '';
    expect(text).toContain('Delivery details');
    expect(text).toContain('Attempts so far: 3');
    // The dead-letter reason is the last error code, shown once as the reason of the dead letter.
    expect(text).toContain('InvalidOperationException');
    expect(text).toContain('Dead letter');
    // The table's Retry and the detail's Retry.
    const retry = [...element.querySelectorAll('button')].filter((b) => b.textContent?.trim() === 'Retry');
    expect(retry).toHaveLength(2);

    retry[1].click();
    const send = http.expectOne((r) => r.method === 'POST' && r.url === '/api/DeliveryLogs/l1/retry');
    expect(send.request.method).toBe('POST');
  });

  it('shows no retry in the details of a sent message', async () => {
    const { fixture, element } = await render();

    const row = [...element.querySelectorAll('tbody tr')].find((r) => r.textContent?.includes('Sports day')) as HTMLElement;
    (row.querySelector('td') as HTMLElement).click();
    fixture.detectChanges();

    expect(element.textContent).toContain('Delivered via SMS');
    const retry = [...element.querySelectorAll('button')].filter((b) => b.textContent?.trim() === 'Retry');
    expect(retry).toHaveLength(1);
  });

  it('shows the channel that carried each sent message next to the channel asked for', async () => {
    const { element } = await render();

    const rows = [...element.querySelectorAll('tbody tr')];
    const sports = rows.find((row) => row.textContent?.includes('Sports day'));
    // The message was asked for on WhatsApp and was sent by SMS.
    expect(sports?.textContent).toContain('WhatsApp');
    expect(sports?.textContent).toContain('SMS');
    // The exam message is still queued, so its row says so (the broadcast list above it also shows the title).
    const queued = rows.find((row) => row.textContent?.includes('Not sent yet'));
    expect(queued?.textContent).toContain('Exam week');
  });

  it('lists past broadcasts with their audience, channels, recipients, sender and delivery summary', async () => {
    const { element } = await render();

    const text = element.textContent ?? '';
    expect(text).toContain('Past broadcasts');
    expect(text).toContain('Parents');
    expect(text).toContain('In app, Email');
    expect(text).toContain('admin@school1.local');
    expect(text).toContain('Sent 10 · Waiting 1 · Failed 1');
  });

  it('sends the channel and day range of the log filters to the API', async () => {
    const { fixture, http } = await render();

    fixture.componentInstance.changeChannel(OutboxChannel.Email);
    http.expectOne((r) => r.url.startsWith('/api/DeliveryLogs') && r.urlWithParams.includes('channel=Email')).flush([]);

    fixture.componentInstance.changeFrom(new Date(2026, 11, 1));
    http.expectOne((r) => r.url.startsWith('/api/DeliveryLogs') && r.urlWithParams.endsWith('from=2026-12-01')).flush([]);

    fixture.componentInstance.changeTo(new Date(2026, 11, 1));
    const range = http.expectOne((r) => r.url.startsWith('/api/DeliveryLogs') && r.urlWithParams.includes('to=2026-12-01'));
    expect(range.request.urlWithParams).toContain('channel=Email');
    expect(range.request.urlWithParams).toContain('from=2026-12-01');
    expect(range.request.urlWithParams).not.toContain('T00%3A');
    expect(range.request.urlWithParams).not.toContain('T00:');
    range.flush([]);
  });

  it('sends the campus of the log filter to the API and lists the campuses to choose from', async () => {
    const { fixture, http, element } = await render();
    expect(element.textContent).toContain('Campus');

    fixture.componentInstance.changeCampus('c1');
    const campus = http.expectOne((r) => r.url.startsWith('/api/DeliveryLogs') && r.urlWithParams.includes('campusId=c1'));
    campus.flush([]);
  });

  it('does not send a range that ends before it starts, and says why', async () => {
    const { fixture, http, element } = await render();

    fixture.componentInstance.changeFrom(new Date(2026, 11, 10));
    http.match((r) => r.url.startsWith('/api/DeliveryLogs')).forEach((r) => r.flush([]));
    fixture.componentInstance.changeTo(new Date(2026, 11, 9));
    fixture.detectChanges();

    expect(http.match((r) => r.url.startsWith('/api/DeliveryLogs'))).toHaveLength(0);
    expect(element.textContent).toContain('The end date is before the start date.');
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
    http.match((r) => r.url.startsWith('/api/DeliveryLogs')).forEach((r) => r.flush([]));

    const host = fixture.componentInstance as unknown as { form: { setValue(v: unknown): void }; send(): void };
    host.form.setValue({ title: 'Exam week', body: 'Exams start on Monday.', audience: 'All', campusId: '', grade: null, roleId: '', sectionId: '' });
    host.send();

    const send = http.expectOne((r) => r.method === 'POST' && r.url === '/api/Broadcasts');
    expect(send.request.method).toBe('POST');
    expect(JSON.parse(send.request.body as string)).toEqual({ title: 'Exam week', body: 'Exams start on Monday.', audience: 'All' });
    send.flush(blob(1));
    // The response is read asynchronously, so the reload is waited for.
    await vi.waitFor(() => {
      http.expectOne((r) => r.method === 'GET' && r.url === '/api/Broadcasts').flush(blob([]));
      http.expectOne((r) => r.url.startsWith('/api/DeliveryLogs')).flush([]);
    });
  });

  it('shows how many people the chosen audience reaches, and recounts when the audience changes', async () => {
    const { fixture, http, element } = await render();
    expect(element.textContent).toContain('This reaches 3 people.');

    fixture.componentInstance.form.controls.audience.setValue(EventAudience.Parents);
    const count = http.expectOne((r) => r.url.startsWith('/api/Broadcasts/recipient-count'));
    expect(count.request.urlWithParams.toLowerCase()).toContain('audience=parents');
    count.flush(blob(12));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('This reaches 12 people.');
    });
  });

  it('narrows the count and the send by campus, class level and role', async () => {
    const { fixture, http } = await render();
    http.match((r) => r.url.startsWith('/api/Broadcasts/recipient-count')).forEach((r) => r.flush(blob(3)));

    const form = fixture.componentInstance.form;
    form.patchValue({ campusId: 'c1', grade: 'Prep' as never, roleId: 'r1' });
    const count = http.expectOne((r) => r.url.startsWith('/api/Broadcasts/recipient-count') && r.urlWithParams.toLowerCase().includes('campusid=c1'));
    expect(count.request.urlWithParams.toLowerCase()).toContain('roleid=r1');
    expect(count.request.urlWithParams.toLowerCase()).toContain('grade=prep');
    count.flush(blob(1));
  });
});
