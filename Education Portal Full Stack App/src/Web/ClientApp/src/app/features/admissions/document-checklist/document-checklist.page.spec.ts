import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { closeDialogs } from '../../../shared/testing/confirm-question';
import { buttonWithText, until } from '../../../shared/testing/http-test-helpers';
import { openedDialog, renderDialog, typeInto } from '../../../shared/testing/render-dialog';
import { configureSignedIn, json } from '../../../testing/signed-in';
import { AccessRight, ModuleCode } from '../../../web-api-client';
import { DocumentAddDialog } from './document-add.dialog';
import { DocumentChecklistPage } from './document-checklist.page';

const URL = '/api/SchoolDocuments';
async function render(rights: AccessRight[]) {
  const http = await configureSignedIn({
    administrator: false,
    master: false,
    modules: [ModuleCode.Admissions],
    rights: [{ module: ModuleCode.Admissions, rights: rights.map((right) => ({ right, allCampuses: true, campusIds: [] })) }],
  });
  const fixture = TestBed.createComponent(DocumentChecklistPage);
  fixture.detectChanges();
  const list = await vi.waitFor(() => http.expectOne((r) => r.method === 'GET' && r.url === URL));
  list.flush(json([{ id: 'd-1', name: 'Birth certificate', isCritical: true }]));
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).toContain('Birth certificate');
  });
  return { fixture, http, element };
}

afterEach(closeDialogs);

describe('DocumentChecklistPage', () => {
  it('adds a document to the checklist and reloads it', async () => {
    const { http, element } = await render([AccessRight.View, AccessRight.Create]);

    buttonWithText(element, 'Add document')!.click();
    const dialog = await openedDialog('app-document-add-dialog');
    typeInto(dialog, 'name', '  Photo  ');
    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    const post = http.expectOne((r) => r.method === 'POST' && r.url === URL);
    expect(JSON.parse(post.request.body)).toEqual({ name: 'Photo', isCritical: false });
    post.flush(json('d-2'));
    await vi.waitFor(() => http.expectOne((r) => r.method === 'GET' && r.url === URL));
  });

  it('offers no way to add a document to someone who may only view', async () => {
    const { element } = await render([AccessRight.View]);

    expect(buttonWithText(element, 'Add document')).toBeUndefined();
  });
});

describe('DocumentAddDialog', () => {
  it.each(['', '   '])('asks for a name and sends nothing when it is "%s"', (name) => {
    const { element, http, type, submit } = renderDialog(DocumentAddDialog, undefined);
    type('name', name);

    submit();

    expect(element.textContent).toContain('Enter the name of the document.');
    http.expectNone(URL);
  });

  it('shows the server message and keeps the name', async () => {
    const { fixture, element, http, close, type, submit } = renderDialog(DocumentAddDialog, undefined);
    type('name', 'Photo');

    submit();
    http.expectOne(URL).flush(json({ errors: { name: ['This document is already on the list.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(element.textContent).toContain('This document is already on the list.'));
    expect(fixture.componentInstance['form'].controls.name.value).toBe('Photo');
    expect(close).not.toHaveBeenCalled();
  });
});
