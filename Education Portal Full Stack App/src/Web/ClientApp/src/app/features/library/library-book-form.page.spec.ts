import { describe, expect, it } from 'vitest';
import { expectFormRoute, renderFormPage } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { AccessRight, ModuleCode } from '../../web-api-client';
import { LibraryBookFormPage } from './library-book-form.page';
import { BARCODE_MAX_LENGTH, ISBN_MAX_LENGTH, parseBarcodes, TITLE_MAX_LENGTH } from './library.logic';

const URL = '/api/Library/books';
const filled = { campusId: 'c-1', title: 'Dune', author: 'Herbert', category: 'Fiction', isbn: '', shelfLocation: '', replacementCost: 12.5, barcodes: 'DUNE-1' };
const open = () => {
  const page = renderFormPage(LibraryBookFormPage, { query: { campusId: 'c-1' } });
  page.http.expectOne('/api/Campuses').flush(json([{ id: 'c-1', name: 'North' }, { id: 'c-2', name: 'South' }]));
  return page;
};

describe('LibraryBookFormPage', () => {
  it('starts on the campus the list was on', async () => {
    const { fixture, form } = open();

    await until(fixture, () => expect(form.value.campusId).toBe('c-1'));
  });

  it('adds the title with every copy, then goes back to its campus', async () => {
    const { fixture, http, form, submit, navigate } = open();
    form.setValue({ ...filled, title: ' Dune ', barcodes: ' DUNE-1, DUNE-2 \n\n DUNE-3 ' });
    form.markAsDirty();

    submit();

    const post = http.expectOne({ method: 'POST', url: URL });
    expect(JSON.parse(post.request.body as string)).toEqual({
      campusId: 'c-1', title: 'Dune', author: 'Herbert', category: 'Fiction', replacementCost: 12.5, barcodes: ['DUNE-1', 'DUNE-2', 'DUNE-3'],
    });
    post.flush(json('b-1'));
    await until(fixture, () => expect(navigate).toHaveBeenCalledWith(['/library'], { queryParams: { campusId: 'c-1' } }));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  it.each([
    ['no campus', { campusId: '' }, 'Choose a campus'],
    ['a title of only spaces', { title: '   ' }, 'Enter the title.'],
    ['a title over the limit', { title: 'x'.repeat(TITLE_MAX_LENGTH + 1) }, 'Enter the title.'],
    ['no author', { author: '' }, 'Enter the author.'],
    ['no category', { category: '' }, 'Enter a category.'],
    ['a negative cost', { replacementCost: -1 }, 'Enter an amount of zero or more.'],
    ['no barcode', { barcodes: ' , \n' }, 'Enter at least one barcode, each up to 50 characters.'],
    ['a barcode over the limit', { barcodes: `A-1, ${'x'.repeat(BARCODE_MAX_LENGTH + 1)}` }, 'Enter at least one barcode, each up to 50 characters.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = open();
    form.setValue({ ...filled, ...wrong });

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone(URL);
  });

  it('sends nothing for an ISBN over the limit', () => {
    const { http, form, submit } = open();
    form.setValue({ ...filled, isbn: '9'.repeat(ISBN_MAX_LENGTH + 1) });

    submit();

    expect(form.get('isbn')!.hasError('maxlength')).toBe(true);
    http.expectNone(URL);
  });

  it('keeps the form and shows why when the server refuses', async () => {
    const { fixture, http, form, submit, messages, navigate } = open();
    form.setValue(filled);

    submit();
    http.expectOne(URL).flush(json({ title: 'Validation', status: 400, errors: { Barcodes: ['This barcode is already used.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(messages()).toEqual(['This barcode is already used.']));
    expect(navigate).not.toHaveBeenCalled();
  });

  it('needs the Create right and the Library module, and asks before typed changes are lost', () =>
    expectFormRoute('library/books/new', ModuleCode.Library, AccessRight.Create));
});

describe('parseBarcodes', () => {
  it('splits on commas and lines and drops the blanks', () => expect(parseBarcodes(' A-1, A-2 \n\n A-3 ')).toEqual(['A-1', 'A-2', 'A-3']));
});
