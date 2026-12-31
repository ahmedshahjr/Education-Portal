import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { FormGroup } from '@angular/forms';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { describe, expect, it, vi } from 'vitest';
import { expectFormRoute, openedDialog, provideRights } from '../../shared/testing/form-test-helpers';
import { AccessRight, API_BASE_URL, ModuleCode } from '../../web-api-client';
import { CoursesPanelComponent } from './courses-panel.component';
import { EnrolmentsPanelComponent } from './enrolments-panel.component';
import { StudentAdmissionPage } from './student-admission.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const OFFERING = '0190f3a0-0000-7000-8000-000000000001';
const TEACHER = '0190f3a0-0000-7000-8000-000000000002';
const STUDENT = '0190f3a0-0000-7000-8000-000000000003';

const offerings = [{ id: OFFERING, level: 'Class1', academicYear: '2026-27', campusId: null }];
const people = (type: string, id: string) => [{ id, firstName: 'Sara', lastName: 'Ali', userType: type }];

interface FormHost {
  form: FormGroup & { setValue(value: unknown): void; patchValue(value: unknown): void };
}

/** Waits until the page has handled the server's answer, so nothing runs after the test has ended. */
async function settled(fixture: { componentInstance: unknown }): Promise<void> {
  await vi.waitFor(() => expect((fixture.componentInstance as { busy(): boolean }).busy()).toBe(false));
}

function configure(rights: readonly AccessRight[] = Object.values(AccessRight)) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }, provideRights(...rights)],
  });
}

describe('CoursesPanelComponent', () => {
  async function render(rights?: readonly AccessRight[]) {
    configure(rights);
    const fixture = TestBed.createComponent(CoursesPanelComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/ClassOfferings')).flush(blob(offerings));
    http.expectOne((r) => r.url.startsWith('/api/UserDetails')).flush(blob(people('Teacher', TEACHER)));
    http.expectOne((r) => r.url.startsWith('/api/Courses') && r.method === 'GET').flush(blob([{ id: 'c1', name: 'Math', classOfferingId: OFFERING, teacherId: TEACHER }]));
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Math');
    });
    return { fixture, http, element };
  }

  it('shows each course with its class and teacher', async () => {
    const { element } = await render();

    expect(element.textContent).toContain('Class 1 · 2026-27');
    expect(element.textContent).toContain('Sara Ali');
  });

  it('names a class with its year and a teacher with a middle name only when there is one', async () => {
    configure();
    const fixture = TestBed.createComponent(CoursesPanelComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http
      .expectOne((r) => r.url.startsWith('/api/ClassOfferings'))
      .flush(blob([{ id: OFFERING, level: 'Playgroup', academicYear: '2026', campusId: null }]));
    http
      .expectOne((r) => r.url.startsWith('/api/UserDetails'))
      .flush(blob([
        { id: TEACHER, firstName: 'Sara', middleName: 'Bano', lastName: 'Ali', userType: 'Teacher' },
        { id: 't2', firstName: 'Omar', middleName: '  ', lastName: 'Khan', userType: 'Teacher' },
      ]));
    http.expectOne((r) => r.url.startsWith('/api/Courses') && r.method === 'GET').flush(blob([
      { id: 'c1', name: 'Math', classOfferingId: OFFERING, teacherId: TEACHER },
      { id: 'c2', name: 'Art', classOfferingId: OFFERING, teacherId: 't2' },
    ]));
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(element.textContent).toContain('Sara Bano Ali');
    });

    expect(element.textContent).toContain('Playgroup · 2026');
    expect(element.textContent).toContain('Omar Khan');
    expect(element.textContent).not.toContain('Omar  Khan');
  });

  it('asks the server for teachers only', async () => {
    configure();
    const fixture = TestBed.createComponent(CoursesPanelComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();

    const request = http.expectOne((r) => r.url.startsWith('/api/UserDetails'));

    expect(request.request.urlWithParams).toContain('userType=Teacher');
  });

  it('adds a course from the dialog and reads the courses again', async () => {
    const { http, element } = await render();
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Add course'))!.click();
    const dialog = await openedDialog('app-course-form-dialog');
    (TestBed.inject(MatDialog).openDialogs[0].componentInstance as FormHost).form.setValue({ classOfferingId: OFFERING, name: 'Science', teacherId: TEACHER });

    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    http.expectOne((r) => r.url.startsWith('/api/Courses') && r.method === 'POST').flush(blob('c2'));
    await vi.waitFor(() => http.expectOne((r) => r.url.startsWith('/api/Courses') && r.method === 'GET').flush(blob([])));
  });

  it('hides Add course from a user who may only view', async () => {
    const { element } = await render([AccessRight.View]);

    expect(element.textContent).not.toContain('Add course');
  });
});

describe('EnrolmentsPanelComponent', () => {
  async function render(rights?: readonly AccessRight[]) {
    configure(rights);
    const fixture = TestBed.createComponent(EnrolmentsPanelComponent);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne((r) => r.url.startsWith('/api/ClassOfferings')).flush(blob(offerings));
    const students = http.expectOne((r) => r.url.startsWith('/api/UserDetails'));
    expect(students.request.urlWithParams).toContain('userType=Student');
    students.flush(blob(people('Student', STUDENT)));
    await fixture.whenStable();
    fixture.detectChanges();
    return { fixture, http, element: fixture.nativeElement as HTMLElement };
  }

  it('enrols a student from the dialog, and starts the next one with the same class', async () => {
    const { http, element } = await render();
    const enrol = () => [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Enrol a student'))!.click();
    const openForm = () => (TestBed.inject(MatDialog).openDialogs[0].componentInstance as FormHost).form;
    enrol();
    const dialog = await openedDialog('app-enrol-student-dialog');
    openForm().setValue({ studentId: STUDENT, classOfferingId: OFFERING });

    dialog.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    http.expectOne((r) => r.url.startsWith('/api/Enrolments') && r.method === 'POST').flush(blob('e1'));
    await vi.waitFor(() => expect(TestBed.inject(MatDialog).openDialogs).toHaveLength(0));
    enrol();
    await openedDialog('app-enrol-student-dialog');
    expect(openForm().value).toEqual({ studentId: '', classOfferingId: OFFERING });
  });

  it('hides Enrol a student from a user who may only view', async () => {
    const { element } = await render([AccessRight.View]);

    expect(element.textContent).toContain('Roll numbers');
    expect(element.textContent).not.toContain('Enrol a student');
  });

  it('shows the roll number of each student in the chosen class and saves an edited one', async () => {
    const { fixture, http, element } = await render();
    const panel = fixture.componentInstance as unknown as {
      loadRollNumbers(id: string): void;
      setDraft(id: string, value: string): void;
      saveRollNumber(row: unknown): void;
      rollRows(): unknown;
    };
    const ENROLMENT = '0190f3a0-0000-7000-8000-000000000009';

    panel.loadRollNumbers(OFFERING);
    http.expectOne((r) => r.url.startsWith('/api/Enrolments') && r.url.includes(`classOfferingId=${OFFERING}`)).flush(
      blob([{ enrolmentId: ENROLMENT, studentId: STUDENT, rollNumber: '5', firstName: 'Sara', lastName: 'Ali', status: 'Active' }])
    );
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('table input')).not.toBeNull();
    });
    const input = element.querySelector('table input') as HTMLInputElement;
    expect(input.value).toBe('5');
    expect(input.maxLength).toBe(20);

    panel.setDraft(ENROLMENT, ' 12B ');
    panel.saveRollNumber({ enrolmentId: ENROLMENT, firstName: 'Sara', lastName: 'Ali' });
    const save = http.expectOne((r) => r.url === '/api/Enrolments/roll-numbers' && r.method === 'POST');
    expect(JSON.parse(save.request.body as string)).toEqual(expect.objectContaining({ enrolmentId: ENROLMENT, rollNumber: '12B' }));
    save.flush(null);
    await vi.waitFor(() => {
      http.expectOne((r) => r.url.startsWith('/api/Enrolments') && r.method === 'GET').flush(blob([]));
    });
  });
});

describe('StudentAdmissionPage', () => {
  function render() {
    configure();
    const fixture = TestBed.createComponent(StudentAdmissionPage);
    fixture.detectChanges();
    return { fixture, http: TestBed.inject(HttpTestingController), element: fixture.nativeElement as HTMLElement };
  }

  it('sends nothing until the required fields are filled in', () => {
    const { fixture, http, element } = render();

    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();

    http.expectNone((r) => r.method === 'POST');
    expect(element.textContent).toContain('This field is required.');
  });

  it('needs the Students module and the Create right, and asks before typed changes are lost', async () => {
    await expectFormRoute('student-admissions', ModuleCode.Students, AccessRight.Create);
  });

  it('admits the student with date-only dates', async () => {
    const { fixture, http, element } = render();
    (fixture.componentInstance as unknown as FormHost).form.patchValue({
      firstName: 'Omar',
      lastName: 'Khan',
      gender: 'Male',
      dateOfBirth: new Date(2015, 4, 17),
      fatherName: 'Imran Khan',
      guardianPhone: '+923001234567',
      nationality: 'Pakistani',
      address: '12 Main Road',
      city: 'Lahore',
      classApplied: 'Class 1',
      admissionDate: new Date(2026, 7, 1),
    });
    fixture.detectChanges();

    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    const request = http.expectOne((r) => r.url.startsWith('/api/StudentAdmissions') && r.method === 'POST');
    expect(JSON.parse(request.request.body as string)).toMatchObject({
      firstName: 'Omar',
      lastName: 'Khan',
      gender: 'Male',
      dateOfBirth: '2015-05-17',
      admissionDate: '2026-08-01',
      guardianPhone: '+923001234567',
    });
    request.flush(blob('s1'), { status: 200, statusText: 'OK' });
    await settled(fixture);
    // The form is ready for the next student: empty, and with no errors shown.
    fixture.detectChanges();
    expect((fixture.componentInstance as unknown as FormHost).form.getRawValue().firstName).toBeNull();
    expect(element.querySelectorAll('mat-error')).toHaveLength(0);
  });

  it('refuses a birth date in the future, and an admission date before the birth date', () => {
    const { fixture } = render();
    const form = (fixture.componentInstance as unknown as FormHost).form;
    const tomorrow = new Date();
    tomorrow.setDate(tomorrow.getDate() + 1);

    form.patchValue({ dateOfBirth: tomorrow, admissionDate: new Date() });
    expect(form.hasError('birthInFuture')).toBe(true);

    form.patchValue({ dateOfBirth: new Date(2016, 0, 1), admissionDate: new Date(2015, 11, 31) });
    expect(form.hasError('admissionBeforeBirth')).toBe(true);
  });

  it('accepts a student who is exactly 3 years old on the admission date, and refuses one who is 2', () => {
    const { fixture } = render();
    const form = (fixture.componentInstance as unknown as FormHost).form;

    form.patchValue({ dateOfBirth: new Date(2023, 7, 1), admissionDate: new Date(2026, 7, 1) });
    expect(form.hasError('ageOutOfRange')).toBe(false);

    form.patchValue({ admissionDate: new Date(2026, 6, 31) });
    expect(form.hasError('ageOutOfRange')).toBe(true);
  });
});
