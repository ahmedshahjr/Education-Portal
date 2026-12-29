import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { EnquiryProfilePage } from './enquiry-profile.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const ENQUIRY = '0190f3a0-0000-7000-8000-000000000030';

const enquiry = {
  id: ENQUIRY,
  code: 'ENQ-0001',
  campusId: 'campus-1',
  campusName: 'Main campus',
  channel: 'Phone',
  status: 'New',
  childName: 'Ali Khan',
  parentName: 'Sara Khan',
  phone: '+923001234567',
  submittedAt: '2026-12-01T09:00:00Z',
};

function render() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(EnquiryProfilePage);
  fixture.componentRef.setInput('id', ENQUIRY);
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

describe('EnquiryProfilePage', () => {
  it('shows the enquiry in the URL with its detail and a link back to the list', async () => {
    const { fixture, http, element } = render();

    http.expectOne(`/api/Admissions/enquiries/${ENQUIRY}`).flush(blob(enquiry));

    await until(fixture, () => expect(element.textContent).toContain('ENQ-0001'));
    expect(element.querySelector('h1')?.textContent).toContain('Ali Khan');
    expect(element.querySelector('a[href="/admissions"]')).not.toBeNull();
    http.expectOne(`/api/Admissions/enquiries/${ENQUIRY}/follow-ups`);
  });

  it('says why an enquiry the server refuses is not shown', async () => {
    const { fixture, http, element } = render();

    http.expectOne(`/api/Admissions/enquiries/${ENQUIRY}`).flush(new Blob(['{}']), { status: 403, statusText: 'Forbidden' });

    await until(fixture, () => expect(element.querySelector('[role="alert"]')?.textContent).toContain('permission'));
  });
});
