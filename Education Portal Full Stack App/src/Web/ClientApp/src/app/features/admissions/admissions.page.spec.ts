import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { CampusScopeService } from '../../core/campus/campus-scope.service';
import { API_BASE_URL, EnquiryChannel, EnquiryStatus } from '../../web-api-client';
import { AdmissionsPage } from './admissions.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const enquiry = {
  id: 'e-1',
  campusId: 'campus-1',
  level: undefined,
  channel: EnquiryChannel.Phone,
  status: EnquiryStatus.New,
  childName: 'Ali Khan',
  parentName: 'Sara Khan',
  phone: '+923001234567',
  email: undefined,
  message: undefined,
  submittedAt: '2026-12-16T10:00:00Z',
  contactedAt: undefined,
  closedAt: undefined,
};

const setup = () => {
  TestBed.configureTestingModule({
    imports: [AdmissionsPage],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: CampusScopeService, useValue: { selectedId: signal('campus-1') } },
    ],
  });
  const fixture = TestBed.createComponent(AdmissionsPage);
  return { fixture, http: TestBed.inject(HttpTestingController) };
};

describe('AdmissionsPage', () => {
  it('lists the enquiries the server returns for the campus', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Admissions/enquiries').flush(json([enquiry]));

    // The generated client reads the response as a blob, so the rows arrive after a few ticks.
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Ali Khan');
      expect(fixture.nativeElement.textContent).toContain('Sara Khan');
    });
    http.verify();
  });

  it('shows a wrong phone number before any request is sent', () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Admissions/enquiries').flush(json([]));

    fixture.componentInstance['startAdd']();
    fixture.detectChanges();
    const form = fixture.componentInstance['form'];
    form.patchValue({ childName: 'Ali', parentName: 'Sara', phone: '12ab' });
    form.controls.phone.markAsTouched();
    fixture.componentInstance['save']();
    fixture.detectChanges();

    expect(form.controls.phone.hasError('phone')).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('A phone number has 7 to 15 digits');
    http.expectNone({ method: 'POST', url: '/api/Admissions/enquiries' });
    http.verify();
  });

  it('records a phone enquiry on the selected campus', () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne('/api/Admissions/enquiries').flush(json([]));

    fixture.componentInstance['startAdd']();
    const form = fixture.componentInstance['form'];
    form.patchValue({ childName: ' Ali ', parentName: 'Sara', phone: '+92 300 1234567' });
    fixture.componentInstance['save']();

    const post = http.expectOne({ method: 'POST', url: '/api/Admissions/enquiries' });
    expect(JSON.parse(post.request.body as string)).toMatchObject({
      campusId: 'campus-1',
      channel: EnquiryChannel.Phone,
      childName: 'Ali',
      parentName: 'Sara',
      phone: '+92 300 1234567',
    });
    post.flush(json('e-2'));
    http.verify();
  });
});
