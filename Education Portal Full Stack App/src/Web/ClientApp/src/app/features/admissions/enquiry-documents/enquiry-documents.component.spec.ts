import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../../core/rights/rights.service';
import { AccessRight, API_BASE_URL, ModuleCode } from '../../../web-api-client';
import { EnquiryDocumentsComponent } from './enquiry-documents.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const URL = '/api/Admissions/enquiries/e-1/documents';
const missing = { documentId: 'd-1', name: 'Birth certificate', isCritical: true, received: false, receivedAt: null };

async function render(rights: AccessRight[]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const http = TestBed.inject(HttpTestingController);
  TestBed.inject(RightsService).load().subscribe();
  http.expectOne('/api/Users/me/rights').flush(
    json({ modules: [{ module: ModuleCode.Admissions, rights: rights.map((right) => ({ right, allCampuses: true, campusIds: [] })) }], isParent: false, isPrincipal: false }),
  );
  await vi.waitFor(() => expect(TestBed.inject(RightsService).loaded()).toBe(true));
  const fixture = TestBed.createComponent(EnquiryDocumentsComponent);
  fixture.componentRef.setInput('enquiryId', 'e-1');
  fixture.detectChanges();
  (await vi.waitFor(() => http.expectOne((r) => r.method === 'GET' && r.url === URL))).flush(json([missing]));
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).toContain('Birth certificate');
  });
  return { fixture, http, element };
}

describe('EnquiryDocumentsComponent', () => {
  it('marks a missing document received and reloads the checklist', async () => {
    const { http, element } = await render([AccessRight.View, AccessRight.Edit]);

    element.querySelector('button')!.click();

    const post = http.expectOne((r) => r.method === 'POST' && r.url === URL);
    expect(JSON.parse(post.request.body)).toEqual({ enquiryId: 'e-1', documentId: 'd-1' });
    post.flush(json('r-1'));
    await vi.waitFor(() => http.expectOne((r) => r.method === 'GET' && r.url === URL));
  });

  it('offers no button to someone without the Edit right', async () => {
    const { element } = await render([AccessRight.View]);

    expect(element.textContent).toContain('Missing');
    expect(element.querySelector('button')).toBeNull();
  });
});
