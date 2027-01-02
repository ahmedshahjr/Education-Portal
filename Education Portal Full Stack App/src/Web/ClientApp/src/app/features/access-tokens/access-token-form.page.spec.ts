import { describe, expect, it, vi } from 'vitest';
import { routes } from '../../app.routes';
import { administratorGuard } from '../../core/auth/auth.guards';
import { unsavedChangesGuard } from '../../shared/components/entity-form/unsaved-changes.guard';
import { renderFormPage } from '../../shared/testing/form-test-helpers';
import { buttonWithText, json, until } from '../../shared/testing/http-test-helpers';
import { AccessTokenFormPage } from './access-token-form.page';

const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const typed = { name: 'Cursor', expiresInDays: 30, currentPassword: 'Password1!' };

function render() {
  const page = renderFormPage(AccessTokenFormPage);
  page.http.expectOne('/api/Campuses').flush(json([{ id: CAMPUS, name: 'North' }]));
  return page;
}

describe('AccessTokenFormPage', () => {
  it('asks before typed changes are lost', () => {
    const layout = routes.find((route) => route.path === '' && route.children !== undefined)!;
    expect(layout.children!.find((route) => route.path === 'settings/api-tokens')?.canActivate).toEqual([administratorGuard]);
    expect(layout.children!.find((route) => route.path === 'settings/api-tokens/new')?.canActivate).toEqual([administratorGuard]);
    expect(layout.children!.find((route) => route.path === 'settings/api-tokens/new')?.canDeactivate).toEqual([unsavedChangesGuard]);

    const { form, fixture } = render();
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
    form.markAsDirty();
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);
  });

  it.each([
    ['a blank name', { name: '   ' }, 'Enter a name of up to 100 characters.'],
    ['a name over the limit', { name: 'x'.repeat(101) }, 'Enter a name of up to 100 characters.'],
    ['0 days', { expiresInDays: 0 }, 'Enter a whole number from 1 to 90.'],
    ['91 days', { expiresInDays: 91 }, 'Enter a whole number from 1 to 90.'],
    ['no password', { currentPassword: '' }, 'Enter your password.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = render();
    form.patchValue({ ...typed, ...wrong });

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone((r) => r.method === 'POST');
  });

  it('shows a new token once, forgets the password, and goes back to the list', async () => {
    const { fixture, http, element, form, submit, navigate } = render();
    form.patchValue({ ...typed, name: ' Cursor ' });
    form.markAsDirty();
    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/McpTokens' });
    expect(JSON.parse(request.request.body as string)).toEqual({ ...typed, scopes: ['mcp:read'], campusIds: [] });
    request.flush(json({ id: 't-1', token: 'ep_mcp_secret', expiresAt: '2026-12-31T00:00:00Z' }));

    await until(fixture, () => expect(element.textContent).toContain('ep_mcp_secret'));
    expect(element.querySelector('form')).toBeNull();
    expect(form.getRawValue().currentPassword).toBe('');
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
    expect(JSON.stringify([history.state, { ...localStorage }, { ...sessionStorage }, location.href])).not.toContain('ep_mcp_secret');

    buttonWithText(element, 'Done').click();
    expect(navigate).toHaveBeenCalledWith(['/settings/api-tokens']);
  });

  it('sends the campuses and what the tool may do', () => {
    const { http, form, submit } = render();
    form.patchValue({ ...typed, campusIds: [CAMPUS], readStudents: true, readFinance: true, writeDrafts: true });

    submit();

    const body = JSON.parse(http.expectOne('/api/McpTokens').request.body as string);
    expect(body.campusIds).toEqual([CAMPUS]);
    expect(body.scopes).toEqual(['mcp:read', 'mcp:students:read', 'mcp:finance:read', 'mcp:write:draft']);
  });

  it('shows why the server refused the token and keeps the name', async () => {
    const { fixture, http, form, submit, messages, navigate } = render();
    form.patchValue(typed);
    submit();

    http.expectOne('/api/McpTokens').flush(json({ errors: { CurrentPassword: ['The password is not right.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(messages()).toEqual(['The password is not right.']));
    expect(form.getRawValue().name).toBe('Cursor');
    expect(navigate).not.toHaveBeenCalled();
    vi.restoreAllMocks();
  });
});
