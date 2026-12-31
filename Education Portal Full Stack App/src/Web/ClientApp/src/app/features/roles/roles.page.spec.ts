import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../core/auth/auth.service';
import { RolesPage } from './roles.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const teacher = {
  id: '0190f3a0-0000-7000-8000-000000000001',
  name: 'Teacher',
  description: 'Teaches classes',
  isSystem: true,
  permissions: [{ module: 'Students', canView: true, canCreate: true, canEdit: false, canDelete: false, canApprove: true, canExport: false }],
};

const registrar = {
  id: '0190f3a0-0000-7000-8000-000000000002',
  name: 'Registrar',
  description: undefined,
  isSystem: false,
  permissions: [],
};

async function render(administrator = true) {
  TestBed.configureTestingModule({
    imports: [RolesPage],
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: AuthService, useValue: { isAdministrator: () => administrator } },
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(RolesPage);
  fixture.detectChanges();

  http.expectOne('/api/SchoolRoles').flush(json([teacher, registrar]));
  http.expectOne('/api/Modules/enabled').flush(json(['Students']));

  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).toContain('View, Create, Approve');
  });
  return { fixture, http, element };
}

describe('RolesPage', () => {
  beforeEach(() => TestBed.resetTestingModule());
  afterEach(() => {
    TestBed.inject(HttpTestingController).verify();
    document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove());
  });

  it('marks a built-in role, shows its description and its approve right, and offers no delete for it', async () => {
    const { element } = await render();

    expect(element.textContent).toContain('Built-in');
    expect(element.textContent).toContain('Teaches classes');
    expect(element.textContent).toContain('View, Create, Approve');
    expect(element.querySelector('[aria-label="Delete Teacher"]')).toBeNull();
    expect(element.querySelector('[aria-label="Delete Registrar"]')).not.toBeNull();
  });

  it('opens the add and edit pages', async () => {
    const { element } = await render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Add role')!.click();
    element.querySelector<HTMLButtonElement>('[aria-label="Edit Registrar"]')!.click();

    expect(navigate.mock.calls.map(([commands]) => commands)).toEqual([['/roles', 'new'], ['/roles', registrar.id]]);
  });

  it('deletes only after the question, and says why the server refused', async () => {
    const { http, element } = await render();
    element.querySelector<HTMLButtonElement>('[aria-label="Delete Registrar"]')!.click();
    await vi.waitFor(() => expect(document.querySelector('.mm-confirm__item')?.textContent).toBe('Registrar'));
    http.expectNone((r) => r.method === 'DELETE');

    document.querySelector<HTMLButtonElement>('mat-dialog-container .mm-btn-danger')!.click();

    const request = await vi.waitFor(() => http.expectOne({ method: 'DELETE', url: `/api/SchoolRoles/${registrar.id}` }));
    request.flush(json({ errors: { Role: ['The role is still in use.'] } }), { status: 400, statusText: 'Bad Request' });
    await vi.waitFor(() => expect(document.body.textContent).toContain('The role is still in use.'));
  });

  it('only lists the roles for a user who is not an administrator, whom the server would refuse', async () => {
    const { element } = await render(false);

    expect(element.textContent).toContain('Registrar');
    expect(element.textContent).not.toContain('Add role');
    expect(element.querySelector('[aria-label="Edit Registrar"]')).toBeNull();
    expect(element.querySelector('[aria-label="Delete Registrar"]')).toBeNull();
  });
});
