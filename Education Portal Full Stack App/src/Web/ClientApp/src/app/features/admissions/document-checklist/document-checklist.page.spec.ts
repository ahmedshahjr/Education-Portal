import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../../core/rights/rights.service';
import { AccessRight, API_BASE_URL, ModuleCode } from '../../../web-api-client';
import { DocumentChecklistPage } from './document-checklist.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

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
  const fixture = TestBed.createComponent(DocumentChecklistPage);
  fixture.detectChanges();
  const list = await vi.waitFor(() => http.expectOne((r) => r.method === 'GET' && r.url === '/api/SchoolDocuments'));
  list.flush(json([{ id: 'd-1', name: 'Birth certificate', isCritical: true }]));
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).toContain('Birth certificate');
  });
  return { fixture, http, element };
}

describe('DocumentChecklistPage', () => {
  it('adds a document to the checklist and reloads it', async () => {
    const { fixture, http, element } = await render([AccessRight.View, AccessRight.Create]);
    const name = element.querySelector('input[formcontrolname="name"]') as HTMLInputElement;
    name.value = '  Photo  ';
    name.dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    fixture.detectChanges();

    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/SchoolDocuments');
    expect(JSON.parse(post.request.body)).toEqual({ name: 'Photo', isCritical: false });
    post.flush(json('d-2'));
    await vi.waitFor(() => http.expectOne((r) => r.method === 'GET' && r.url === '/api/SchoolDocuments'));
  });

  it('asks for a name and sends nothing when it is blank', async () => {
    const { fixture, http, element } = await render([AccessRight.View, AccessRight.Create]);

    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    fixture.detectChanges();

    expect(element.textContent).toContain('Enter the name of the document.');
    http.expectNone((r) => r.method === 'POST');
  });

  it('shows no form to someone who may only view', async () => {
    const { element } = await render([AccessRight.View]);

    expect(element.querySelector('form')).toBeNull();
  });
});
