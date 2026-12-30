import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../core/auth/auth.service';
import { RightsService } from '../../core/rights/rights.service';
import { json, moduleRights, settle } from '../../shared/testing/http-test-helpers';
import { API_BASE_URL } from '../../web-api-client';
import { PeoplePage } from './people.page';

const PERSON = '0190f3a0-0000-7000-8000-000000000021';

/** Renders the users list for an administrator, or for a user with these rights in the Staff module. */
async function render(administrator: boolean, ...grants: string[]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }],
  });
  const http = TestBed.inject(HttpTestingController);
  TestBed.inject(AuthService).initialize().subscribe();
  const fixture = TestBed.createComponent(PeoplePage);
  fixture.detectChanges();
  await vi.waitFor(() => {
    for (const request of http.match(() => true)) {
      if (request.request.url === '/api/Users/me') {
        request.flush(json({ id: 'user-1', userName: 'staff', roles: administrator ? ['Administrator'] : [], mustChangePassword: false }));
      } else if (request.request.url === '/api/Users/me/rights') {
        request.flush(json(moduleRights('Staff', ...grants)));
      } else {
        request.flush(json([{ id: PERSON, firstName: 'Ayesha', lastName: 'Khan', userType: 'Teacher' }]));
      }
    }
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Ayesha Khan');
    expect(TestBed.inject(RightsService).loaded()).toBe(true);
  });
  await settle(fixture);
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

const link = (element: HTMLElement, href: string) => element.querySelector(`a[href="${href}"]`);

afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove()));

describe('PeoplePage (integration)', () => {
  it('links an administrator to the add page and to each user, and names the user on both buttons', async () => {
    const { element } = await render(true, 'View', 'Edit');

    expect(link(element, '/people/new')?.textContent).toContain('Add user');
    expect(link(element, `/people/${PERSON}`)?.getAttribute('aria-label')).toBe('Edit Ayesha Khan');
    expect(element.querySelector('.mm-delete-btn')?.getAttribute('aria-label')).toBe('Delete Ayesha Khan');
  });

  it('deletes only after the question that names the user', async () => {
    const { element, http } = await render(true, 'View');

    element.querySelector<HTMLButtonElement>('.mm-delete-btn')!.click();
    await vi.waitFor(() => expect(document.querySelector('.mm-confirm__item')?.textContent).toBe('Ayesha Khan'));
    http.expectNone((r) => r.method === 'DELETE');
    document.querySelector<HTMLButtonElement>('mat-dialog-container .mm-btn-danger')!.click();

    await vi.waitFor(() => http.expectOne((r) => r.method === 'DELETE' && r.url === `/api/UserDetails/${PERSON}`));
  });

  it('offers no add, edit or delete to a user who may only view', async () => {
    const { element } = await render(false, 'View');

    expect(link(element, '/people/new')).toBeNull();
    expect(link(element, `/people/${PERSON}`)).toBeNull();
    expect(element.querySelector('.mm-delete-btn')).toBeNull();
  });

  it.each(['Edit', 'Unmask'])('opens a user for the %s right, which verifies or shows the identity number, but adds and deletes nothing', async (right) => {
    const { element } = await render(false, 'View', right);

    expect(link(element, `/people/${PERSON}`)).not.toBeNull();
    expect(link(element, '/people/new')).toBeNull();
    expect(element.querySelector('.mm-delete-btn')).toBeNull();
  });
});
