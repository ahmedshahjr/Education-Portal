import { describe, expect, it } from 'vitest';
import { expectFormRoute, renderFormPage } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { AccessRight, ModuleCode } from '../../web-api-client';
import { SchoolProfileFormPage } from './school-profile-form.page';

const saved = {
  tagline: 'Hello',
  about: 'About us',
  establishedYear: 1998,
  genderPolicy: 'GirlsOnly',
  visitingHours: null,
  virtualTourUrl: 'https://example.com/tour',
  isPublished: true,
  showFeeOnPublicPage: false,
};

async function open(profile: unknown = saved) {
  const page = renderFormPage(SchoolProfileFormPage);
  page.http.expectOne({ method: 'GET', url: '/api/SchoolProfile' }).flush(json(profile));
  await until(page.fixture, () => expect(page.element.querySelector('textarea')).not.toBeNull());
  return page;
}

describe('SchoolProfileFormPage', () => {
  it('needs the School module and the Edit right, and asks before typed changes are lost', async () => {
    await expectFormRoute('school-page/edit', ModuleCode.School, AccessRight.Edit);
  });

  it('starts from the saved text, saves it trimmed and goes back to the school page', async () => {
    const { fixture, http, form, submit, navigate } = await open();
    form.patchValue({ tagline: ' Learning together ', visitingHours: ' 9 to 12 ', virtualTourUrl: '' });

    submit();

    const put = http.expectOne({ method: 'PUT', url: '/api/SchoolProfile' });
    expect(JSON.parse(put.request.body as string)).toEqual({
      tagline: 'Learning together',
      about: 'About us',
      establishedYear: 1998,
      genderPolicy: 'GirlsOnly',
      visitingHours: '9 to 12',
      showFeeOnPublicPage: false,
    });
    put.flush(null);
    await until(fixture, () => expect(navigate).toHaveBeenCalledWith(['/school-page']));
  });

  it.each([
    ['no tagline', { tagline: '' }, 'This field is required.'],
    ['no text', { about: '' }, 'This field is required.'],
    ['a year before 1800', { establishedYear: 1799 }, 'Enter a year from 1800 to this year.'],
    ['a year after this one', { establishedYear: new Date().getFullYear() + 1 }, 'Enter a year from 1800 to this year.'],
    ['a tour link that is not a web address', { virtualTourUrl: 'example.com/tour' }, 'Enter a full web address that starts with http:// or https://.'],
  ])('sends nothing for %s and says why', async (_, wrong, message) => {
    const { http, form, submit, messages } = await open();
    form.patchValue(wrong);

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone((r) => r.method === 'PUT');
  });

  it.each([1800, new Date().getFullYear()])('accepts the year %s', async (establishedYear) => {
    const { form } = await open();
    form.patchValue({ establishedYear });
    expect(form.valid).toBe(true);
  });

  it('never sends the empty form when the saved page could not be read', async () => {
    const { fixture, http, element, form, submit } = renderFormPage(SchoolProfileFormPage);
    http.expectOne({ method: 'GET', url: '/api/SchoolProfile' }).flush(json({ title: 'Error', status: 500 }), { status: 500, statusText: 'Error' });
    await until(fixture, () => expect(element.querySelector('[role="alert"]')).not.toBeNull());
    form.patchValue({ tagline: 'New', about: 'New' });

    submit();

    http.expectNone((r) => r.method === 'PUT');
  });
});
