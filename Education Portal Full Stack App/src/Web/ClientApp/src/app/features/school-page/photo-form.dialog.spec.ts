import { describe, expect, it } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { PhotoFormDialog } from './photo-form.dialog';
import { PHOTO_MAX_BYTES } from './photos.logic';

const photo = (type: string, size = 1000) => new File([new Uint8Array(size)], 'campus.img', { type });

function open() {
  const dialog = renderFormDialog(PhotoFormDialog, { sortOrder: 4 });
  /** Picks a file as the browser's file window does. */
  const pick = (file: File) => {
    const input = dialog.element.querySelector<HTMLInputElement>('input[type="file"]')!;
    Object.defineProperty(input, 'files', { configurable: true, value: { item: () => file } });
    input.dispatchEvent(new Event('change'));
    dialog.fixture.detectChanges();
  };
  return { ...dialog, pick };
}

describe('PhotoFormDialog', () => {
  it.each(['image/png', 'image/jpeg', 'image/webp'])('adds a %s photo at the end of the gallery', async (type) => {
    const { fixture, http, element, form, submit, close, pick } = open();
    pick(photo(type));
    expect(element.textContent).toContain('campus.img');
    form.patchValue({ caption: '  The library  ' });

    submit();

    const post = http.expectOne((r) => r.method === 'POST' && r.url.startsWith('/api/SchoolPhotos'));
    const sent = [...(post.request.body as FormData).values()];
    expect(sent).toContain('The library');
    expect(sent).toContain('4');
    post.flush(json('00000000-0000-0000-0000-000000000001'));
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it('asks for a photo when none was chosen', () => {
    const { http, submit, messages } = open();

    submit();

    expect(messages()).toEqual(['Choose a photo.']);
    http.expectNone((r) => r.method === 'POST');
  });

  it.each([
    ['a GIF', 'image/gif', 1000, 'PNG, JPEG or WebP'],
    ['a PDF', 'application/pdf', 1000, 'PNG, JPEG or WebP'],
    ['a file with no type', '', 1000, 'PNG, JPEG or WebP'],
    ['an empty file', 'image/png', 0, 'The photo is empty.'],
    ['a photo one byte over 2 MB', 'image/png', PHOTO_MAX_BYTES + 1, 'The photo must be at most 2 MB.'],
  ])('refuses %s and says why', (_, type, size, message) => {
    const { http, form, submit, messages, pick } = open();

    pick(photo(type, size));

    expect(messages()[0]).toContain(message);
    expect(form.getRawValue().file).toBeNull();
    submit();
    http.expectNone((r) => r.method === 'POST');
  });

  it('accepts a photo of exactly 2 MB', () => {
    const { form, pick } = open();
    pick(photo('image/png', PHOTO_MAX_BYTES));
    expect(form.valid).toBe(true);
  });

  it('asks before typed changes are lost', () => expectCancelToAsk(open()));
});
