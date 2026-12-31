import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { dialogClosed, dialogErrors, openedDialog, removeOverlays, saveDialog, typeInto } from '../../shared/testing/open-dialog';
import { SchoolSummaryDto } from '../../web-api-client';
import { SchoolProfileComponent } from './school-profile.component';

const SCHOOL = '0190f3a0-0000-7000-8000-000000000005';

function render(isMaster = false) {
  TestBed.configureTestingModule({ imports: [SchoolProfileComponent], providers: [provideHttpClient(), provideHttpClientTesting()] });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(SchoolProfileComponent);
  fixture.componentRef.setInput(
    'school',
    new SchoolSummaryDto({ id: SCHOOL, name: 'School One', domain: 'school1.com', isMaster, countryId: undefined, countryPackCode: undefined, countryPackVersion: undefined, subscriptionStatus: undefined, trialEndDate: undefined })
  );
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  /** Opens the dialog and returns its fields. */
  const edit = async () => {
    element.querySelector('button')!.click();
    const dialog = await openedDialog();
    const input = (name: string) => dialog.querySelector<HTMLInputElement>(`input[formcontrolname="${name}"]`)!;
    return { dialog, input };
  };
  return { fixture, http, element, edit };
}

describe('SchoolProfileComponent', () => {
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    removeOverlays();
  });

  it('shows the school as it is, and the same values in the dialog', async () => {
    const { element, edit } = render();

    expect(element.textContent).toContain('School One');
    expect(element.textContent).toContain('school1.com');
    expect(element.querySelector('form')).toBeNull();
    const { input } = await edit();
    expect(input('name').value).toBe('School One');
    expect(input('domain').value).toBe('school1.com');
  });

  it('asks before a changed form closes, and leaves the school as it was', async () => {
    const { element, edit } = render();
    const { dialog } = await edit();
    typeInto(dialog, 'name', 'School Uno');

    dialog.querySelector<HTMLButtonElement>('mat-dialog-actions button[type="button"]')!.click();
    await vi.waitFor(() => expect(document.querySelector('.mm-confirm__title')?.textContent).toBe('Leave without saving?'));
    document.querySelector<HTMLButtonElement>('.mm-confirm__actions .mm-btn-danger')!.click();

    await dialogClosed();
    expect(element.textContent).toContain('School One');
  });

  it('locks the domain of the master tenant', async () => {
    const { edit } = render(true);
    const { input } = await edit();

    expect(input('domain').disabled).toBe(true);
  });

  it.each([
    ['no name', 'name', '', "Enter the school's name."],
    ['no domain', 'domain', '', 'Enter the domain.'],
    ['a domain with a path', 'domain', 'school.com/path', 'Enter a host name such as school1.com.'],
  ])('sends nothing for %s and says why', async (_, field, value, message) => {
    const { edit } = render();
    const { dialog } = await edit();
    typeInto(dialog, field, value);

    saveDialog();

    expect(dialogErrors()).toBe(message);
  });

  it('sends the name and the lower-case domain, then reports the saved school', async () => {
    const { fixture, http, edit } = render();
    const saved = vi.fn();
    fixture.componentInstance.saved.subscribe(saved);
    const { dialog } = await edit();

    typeInto(dialog, 'name', '  School Uno ');
    typeInto(dialog, 'domain', 'Uno.Example.com');
    saveDialog();

    const request = http.expectOne(`/api/Schools/${SCHOOL}`);
    expect(request.request.method).toBe('PUT');
    expect(JSON.parse(request.request.body as string)).toMatchObject({ name: 'School Uno', domain: 'uno.example.com' });
    request.flush(null, { status: 204, statusText: 'No Content' });

    // The generated client reads the response asynchronously.
    await vi.waitFor(() => expect(saved).toHaveBeenCalledWith(expect.objectContaining({ id: SCHOOL, name: 'School Uno', domain: 'uno.example.com' })));
  });

  it('shows the server message and keeps the input when a save is refused', async () => {
    const { http, edit } = render();
    const { dialog, input } = await edit();
    typeInto(dialog, 'domain', 'taken.example.com');
    saveDialog();

    http
      .expectOne(`/api/Schools/${SCHOOL}`)
      .flush(
        new Blob([JSON.stringify({ title: 'Validation failed', status: 400, errors: { Domain: ['Another school already uses this domain.'] } })], { type: 'application/json' }),
        { status: 400, statusText: 'Bad Request' }
      );
    await vi.waitFor(() => expect(dialogErrors()).toBe('Another school already uses this domain.'));
    expect(input('domain').value).toBe('taken.example.com');
  });
});
