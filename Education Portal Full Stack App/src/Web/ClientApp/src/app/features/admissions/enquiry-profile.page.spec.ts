import { describe, expect, it } from 'vitest';
import { json, mountProfile, until } from '../../shared/testing/http-test-helpers';
import { EnquiryProfilePage } from './enquiry-profile.page';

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

describe('EnquiryProfilePage', () => {
  it('shows the enquiry in the URL with its detail and a link back to the list', async () => {
    const { fixture, http, element } = mountProfile(EnquiryProfilePage, ENQUIRY);

    http.expectOne(`/api/Admissions/enquiries/${ENQUIRY}`).flush(json(enquiry));

    await until(fixture, () => expect(element.textContent).toContain('ENQ-0001'));
    expect(element.querySelector('h1')?.textContent).toContain('Ali Khan');
    expect(element.querySelector('a[href="/admissions"]')).not.toBeNull();
    http.expectOne(`/api/Admissions/enquiries/${ENQUIRY}/follow-ups`);
  });

  it('says why an enquiry the server refuses is not shown', async () => {
    const { fixture, http, element } = mountProfile(EnquiryProfilePage, ENQUIRY);

    http.expectOne(`/api/Admissions/enquiries/${ENQUIRY}`).flush(new Blob(['{}']), { status: 403, statusText: 'Forbidden' });

    await until(fixture, () => expect(element.querySelector('[role="alert"]')?.textContent).toContain('permission'));
  });
});
