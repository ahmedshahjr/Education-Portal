import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { configureSignedIn, json } from '../../../testing/signed-in';
import { answerYes, closeDialogs } from '../../../shared/testing/confirm-question';
import { AccessRight, ModuleCode } from '../../../web-api-client';
import { EnquiryDocumentsComponent } from './enquiry-documents.component';

const URL = '/api/Admissions/enquiries/e-1/documents';
const missing = { documentId: 'd-1', name: 'Birth certificate', isCritical: true, received: false, receivedAt: null };

async function render(rights: AccessRight[]) {
  const http = await configureSignedIn({
    administrator: false,
    master: false,
    modules: [ModuleCode.Admissions],
    rights: [{ module: ModuleCode.Admissions, rights: rights.map((right) => ({ right, allCampuses: true, campusIds: [] })) }],
  });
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

afterEach(closeDialogs);

describe('EnquiryDocumentsComponent', () => {
  it('asks first, then marks a missing document received and reloads the checklist', async () => {
    const { http, element } = await render([AccessRight.View, AccessRight.Edit]);

    element.querySelector('button')!.click();

    http.expectNone((r) => r.method === 'POST');
    await answerYes('Birth certificate');
    const post = await vi.waitFor(() => http.expectOne((r) => r.method === 'POST' && r.url === URL));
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
