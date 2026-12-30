import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { FormGroup } from '@angular/forms';
import { describe, expect, it, vi } from 'vitest';
import { answerQuestion, expectFormRoute } from '../../shared/testing/form-test-helpers';
import { buttonWithText } from '../../shared/testing/http-test-helpers';
import { AccessRight, API_BASE_URL, ModuleCode } from '../../web-api-client';
import { HomeroomsPage } from './homerooms.page';

/** A JSON response body, as a Blob (the generated client reads response bodies as Blobs). */
const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const CAMPUS = '0190f3a0-0000-7000-8000-000000000021';
const OFFERING = '0190f3a0-0000-7000-8000-000000000022';
const TEACHER = '0190f3a0-0000-7000-8000-000000000023';

function render() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(HomeroomsPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

/** Answers the three lists the page loads: campuses, class offerings and teachers. */
function answerLists(http: HttpTestingController) {
  http.expectOne((r) => r.url.endsWith('/api/Campuses')).flush(blob([{ id: CAMPUS, name: 'Main Campus', code: 'MC', displayCode: 'MC' }]));
  http
    .expectOne((r) => r.url.includes('/api/ClassOfferings'))
    .flush(blob([{ id: OFFERING, level: 'Class1', academicYear: '2026-27', campusId: CAMPUS }]));
  http
    .expectOne((r) => r.url.includes('/api/UserDetails'))
    .flush(blob([{ id: TEACHER, firstName: 'Sara', lastName: 'Ali', userType: 'Teacher' }]));
}

describe('HomeroomsPage', () => {
  it('loads the campuses, classes and teachers to choose from', async () => {
    const { http, fixture } = render();

    answerLists(http);
    const page = fixture.componentInstance as unknown as {
      campuses: () => { name: string }[];
      offerings: () => { academicYear: string }[];
      teachers: () => { firstName: string }[];
    };
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(page.campuses().map((c) => c.name)).toEqual(['Main Campus']);
    });
    expect(page.offerings().map((o) => o.academicYear)).toEqual(['2026-27']);
    expect(page.teachers().map((t) => t.firstName)).toEqual(['Sara']);
  });

  const typed = { campusId: CAMPUS, classOfferingId: OFFERING, section: 'A', teacherId: TEACHER };
  const refused = { status: 400, statusText: 'Bad Request' };

  function open() {
    const page = render();
    answerLists(page.http);
    const { fixture, element } = page;
    return {
      ...page,
      form: (fixture.componentInstance as unknown as { form: FormGroup }).form,
      press: (text: string) => {
        buttonWithText(element, text)!.click();
        fixture.detectChanges();
      },
      messages: () => [...element.querySelectorAll('mat-error, [role="alert"]')].map((node) => node.textContent!.trim()),
    };
  }

  it('sends the assignment, then keeps the class for the next section and shows no error on the emptied fields', async () => {
    const { http, form, press, messages, fixture } = open();
    form.setValue({ ...typed, section: ' A ' });
    form.markAsDirty();

    press('Save');

    const request = http.expectOne((r) => r.url.endsWith('/api/Homerooms') && r.method === 'POST');
    expect(JSON.parse(request.request.body as string)).toEqual(typed);
    request.flush(blob(TEACHER));
    // The reply is read asynchronously; the form clears only when it has been handled, before the test ends.
    await vi.waitFor(() => expect(form.getRawValue()).toEqual({ campusId: CAMPUS, classOfferingId: OFFERING, section: '', teacherId: '' }));
    fixture.detectChanges();
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
    expect(messages()).toEqual([]);
  });

  it.each([
    ['no campus', { campusId: '' }, 'This field is required.'],
    ['no class', { classOfferingId: '' }, 'This field is required.'],
    ['no section', { section: '' }, 'Enter the section, such as A.'],
    ['a section longer than the server allows', { section: 'ABCDEFGHIJK' }, 'The section can be at most 10 characters.'],
    ['no teacher', { teacherId: '' }, 'This field is required.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, press, messages } = open();
    form.setValue({ ...typed, ...wrong });

    press('Save');

    http.expectNone((r) => r.url.endsWith('/api/Homerooms'));
    expect(messages()).toEqual([message]);
  });

  it('shows why the server refused the assignment and keeps what was typed', async () => {
    const { fixture, http, form, press, messages } = open();
    form.setValue(typed);
    press('Save');

    http.expectOne((r) => r.url.endsWith('/api/Homerooms')).flush(blob({ errors: { Section: ['The section has a homeroom teacher.'] } }), refused);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['The section has a homeroom teacher.']);
    });
    expect(form.getRawValue()).toEqual(typed);
  });

  it('empties the form on Cancel, after a question when something was typed', async () => {
    const { form, press } = open();
    form.setValue(typed);
    form.markAsDirty();

    press('Cancel');
    await answerQuestion('Leave without saving?', 'Keep editing');
    expect(form.getRawValue()).toEqual(typed);
    press('Cancel');
    await answerQuestion('Leave without saving?', 'Discard changes');

    expect(form.getRawValue()).toEqual({ campusId: '', classOfferingId: '', section: '', teacherId: '' });
  });

  it('needs the Academic setup module and the Edit right, and asks before typed changes are lost', async () => {
    await expectFormRoute('homerooms', ModuleCode.AcademicSetup, AccessRight.Edit);
  });
});
