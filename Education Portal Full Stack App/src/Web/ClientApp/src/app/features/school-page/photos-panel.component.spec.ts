import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { answerQuestion, openedDialog, provideRights } from '../../shared/testing/form-test-helpers';
import { buttonWithText, json, until } from '../../shared/testing/http-test-helpers';
import { AccessRight, API_BASE_URL } from '../../web-api-client';
import { PhotosPanelComponent } from './photos-panel.component';
import { PHOTO_KINDS, photoKindLabel } from './school-page.labels';

const library = { id: 'p1', kind: 'Campus', caption: 'The library', version: 'v1' };

async function render(...rights: AccessRight[]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }, provideRights(...rights)],
  });
  const fixture = TestBed.createComponent(PhotosPanelComponent);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http.expectOne({ method: 'GET', url: '/api/SchoolPhotos' }).flush(json([library]));
  const element = fixture.nativeElement as HTMLElement;
  await until(fixture, () => expect(element.querySelector('img')).not.toBeNull());
  return { fixture, http, element };
}

describe('PhotosPanelComponent', () => {
  it('opens the form for a new photo', async () => {
    const { element } = await render(AccessRight.Create);
    buttonWithText(element, 'Add photo')!.click();
    expect((await openedDialog('app-photo-form-dialog')).textContent).toContain('Choose photo');
  });

  it('names the photo before it deletes it, then reads the gallery again', async () => {
    const { fixture, http, element } = await render(AccessRight.Delete);

    element.querySelector<HTMLButtonElement>('.mm-delete-btn')!.click();
    await answerQuestion('The library', 'Delete');

    http.expectOne({ method: 'DELETE', url: '/api/SchoolPhotos/p1' }).flush(null);
    await until(fixture, () => http.expectOne({ method: 'GET', url: '/api/SchoolPhotos' }).flush(json([])));
    await until(fixture, () => expect(element.textContent).toContain('No photos yet.'));
  });

  it('only shows the photos to someone who may not change them', async () => {
    const { element } = await render(AccessRight.View);
    expect(element.querySelectorAll('button')).toHaveLength(0);
  });

  it('offers each photo kind with its own label', () => {
    const labels = PHOTO_KINDS.map((kind) => photoKindLabel(kind));
    expect(labels.every((text) => text.length > 0)).toBe(true);
    expect(new Set(labels).size).toBe(PHOTO_KINDS.length);
  });
});
