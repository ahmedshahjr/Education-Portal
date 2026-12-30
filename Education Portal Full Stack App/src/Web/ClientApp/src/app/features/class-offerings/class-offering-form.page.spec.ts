import { describe, expect, it, vi } from 'vitest';
import { expectFormRoute, renderFormPage } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { AccessRight, ModuleCode } from '../../web-api-client';
import { CLASS_LEVELS, classLevelLabel } from '../school-page/school-page.labels';
import { ClassOfferingFormPage } from './class-offering-form.page';

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const OTHER_CAMPUS = '0190f3a0-0000-7000-8000-000000000004';
const OFFERING = '0190f3a0-0000-7000-8000-000000000010';
const refused = { status: 400, statusText: 'Bad Request' };
const campuses = [{ id: CAMPUS, name: 'Main campus' }, { id: OTHER_CAMPUS, name: 'North campus' }];
const offering = {
  id: OFFERING, campusId: CAMPUS, level: 'Class2', academicYear: '2026-27', monthlyFee: 5000, admissionFee: 100, currencyCode: 'PKR',
  seatsTotal: 30, seatsAvailable: 12, status: 'Open', showFee: false,
};
const typed = { academicYear: '2026-27', currencyCode: 'pkr', monthlyFee: 5000, seatsTotal: 30, seatsAvailable: 30 };

function render(route: Parameters<typeof renderFormPage>[1], list: unknown[] = campuses) {
  const page = renderFormPage(ClassOfferingFormPage, route);
  page.http.expectOne('/api/Campuses').flush(json(list));
  return page;
}

async function edit(rows: unknown[] = [offering]) {
  const page = render({ params: { offeringId: OFFERING } });
  page.http.expectOne((r) => r.url.startsWith('/api/ClassOfferings')).flush(json(rows));
  await vi.waitFor(() => expect(page.form.getRawValue().academicYear + page.fixture.componentInstance['errors']().join()).not.toBe(''));
  page.fixture.detectChanges();
  return page;
}

describe('ClassOfferingFormPage: add', () => {
  it('adds an offering to the campus of the list with the currency in capitals, and goes back to it', async () => {
    const { fixture, http, form, submit, navigate } = render({ query: { campusId: CAMPUS } });
    form.patchValue(typed);
    form.markAsDirty();
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);

    submit();

    const request = http.expectOne((r) => r.url.startsWith('/api/ClassOfferings') && r.method === 'POST');
    expect(JSON.parse(request.request.body as string)).toEqual({
      ...typed, campusId: CAMPUS, currencyCode: 'PKR', level: 'Class1', status: 'Open', showFee: true,
    });
    request.flush(json(OFFERING));
    await vi.waitFor(() => expect(navigate).toHaveBeenCalledWith(['/class-offerings'], { queryParams: { campusId: CAMPUS } }));
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  it('starts with the only campus of the school', async () => {
    const { form } = render({}, [campuses[0]]);

    await vi.waitFor(() => expect(form.getRawValue().campusId).toBe(CAMPUS));
  });

  const number = 'Enter a number of 0 or more.';
  it.each([
    ['no campus', { campusId: null }, 'This field is required.'],
    ['no academic year', { academicYear: '' }, 'Use a year like 2026 or 2026-27.'],
    ['an academic year of two digits', { academicYear: '26' }, 'Use a year like 2026 or 2026-27.'],
    ['a currency of two letters', { currencyCode: 'RS' }, 'Use a three-letter currency code.'],
    ['no monthly fee', { monthlyFee: null }, number],
    ['a monthly fee below 0', { monthlyFee: -1 }, number],
    ['an admission fee below 0', { admissionFee: -1 }, number],
    ['no seats in total', { seatsTotal: null }, number],
    ['seats left below 0', { seatsAvailable: -1 }, number],
    ['more seats left than seats in total', { seatsTotal: 10, seatsAvailable: 11 }, 'The seats left cannot be more than the seats in total.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = render({ query: { campusId: CAMPUS } });
    form.patchValue({ ...typed, ...wrong });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toEqual([message]);
  });

  it('takes 0 for every number, and as many seats left as in total', () => {
    const { form } = render({ query: { campusId: CAMPUS } });

    form.patchValue({ ...typed, monthlyFee: 0, admissionFee: 0, seatsTotal: 0, seatsAvailable: 0 });

    expect(form.valid).toBe(true);
  });

  it('offers each class level with its own label', () => {
    const { fixture } = render({});
    const labels = fixture.componentInstance['levels'].map((level) => classLevelLabel(level));

    expect(fixture.componentInstance['levels']).toEqual(CLASS_LEVELS);
    expect(labels.every((text) => text.length > 0)).toBe(true);
    expect(new Set(labels).size).toBe(CLASS_LEVELS.length);
  });
});

describe('ClassOfferingFormPage: edit', () => {
  it('opens with the saved values, keeps the campus and the class, shows why the server refused the save and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, navigate } = await edit();
    const { id: _id, campusId, level, ...details } = offering;
    expect(form.getRawValue()).toEqual({ campusId, level, ...details });
    expect(form.controls['campusId'].disabled && form.controls['level'].disabled).toBe(true);
    form.patchValue({ monthlyFee: 6000 });

    submit();

    const request = http.expectOne({ method: 'PUT', url: `/api/ClassOfferings/${OFFERING}` });
    expect(JSON.parse(request.request.body as string)).toEqual({ ...details, monthlyFee: 6000 });
    request.flush(json({ errors: { AcademicYear: ['The campus offers this class already.'] } }), refused);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['The campus offers this class already.']);
    });
    expect(form.getRawValue().monthlyFee).toBe(6000);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('says so and saves nothing when the offering is gone', async () => {
    const { http, form, submit, messages } = await edit([]);
    expect(messages()[0]).toContain('This class offering was not found.');
    form.patchValue(typed);

    submit();

    http.expectNone((r) => r.method === 'PUT');
  });
});

describe('class offering form routes', () => {
  it.each([
    ['class-offerings/new', AccessRight.Create],
    ['class-offerings/:offeringId/edit', AccessRight.Edit],
  ])('%s needs the School module and the %s right, and asks before typed changes are lost', async (path, right) => {
    await expectFormRoute(path, ModuleCode.School, right);
  });
});
