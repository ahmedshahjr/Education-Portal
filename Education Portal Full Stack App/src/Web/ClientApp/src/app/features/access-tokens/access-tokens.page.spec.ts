import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { AuthService } from '../../core/auth/auth.service';
import { API_BASE_URL } from '../../web-api-client';
import { AccessTokensPage } from './access-tokens.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const TOKEN = '0190f3a0-0000-7000-8000-000000000050';

const token = {
  id: TOKEN,
  name: 'Claude',
  prefix: 'abcdef012345',
  ownerName: 'admin@school.localhost',
  scopes: ['mcp:read'],
  campusIds: [],
  created: '2026-12-01T00:00:00Z',
  expiresAt: '2026-12-31T00:00:00Z',
  state: 'Active',
};

const on = { schoolEnabled: true, globalEnabled: true, blocked: false };

async function render(tokens: unknown[] = [token], status: unknown = on, administrator = true) {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: AuthService, useValue: { isAdministrator: () => administrator } },
    ],
  });
  const fixture = TestBed.createComponent(AccessTokensPage);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  if (administrator) {
    http.expectOne('/api/McpSettings').flush(blob(status));
  }
  http.expectOne('/api/McpTokens').flush(blob(tokens));
  http.expectOne('/api/Campuses').flush(blob([]));
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(() => {
    fixture.detectChanges();
    expect(element.textContent).not.toContain('Loading tokens');
    expect(element.textContent).toContain('API tokens and MCP');
  });
  return { fixture, http, element };
}

function button(element: HTMLElement, text: string) {
  return [...element.querySelectorAll('button')].find((b) => b.textContent?.includes(text));
}

function fill(element: HTMLElement, name: string, value: string) {
  const input = element.querySelector<HTMLInputElement>(`input[formcontrolname="${name}"]`)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

describe('AccessTokensPage', () => {
  it('lists the tokens without any secret', async () => {
    const { element } = await render();

    await vi.waitFor(() => expect(element.querySelectorAll('tbody tr')).toHaveLength(1));
    expect(element.textContent).toContain('abcdef012345');
    expect(element.textContent).toContain('All campuses');
    expect(element.textContent).not.toContain('ep_mcp_');
  });

  it('says why tokens do not work while the portal owner blocks the school', async () => {
    const { fixture, element } = await render([], { schoolEnabled: true, globalEnabled: true, blocked: true });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('has blocked AI tool access');
    });
  });

  it('gives staff no school switch but lets them make their own token', async () => {
    const { element } = await render([token], on, false);

    expect(element.querySelector('mat-slide-toggle')).toBeNull();
    expect(button(element, 'New token')).toBeDefined();
  });

  it.each([
    ['name', '   '],
    ['name', 'x'.repeat(101)],
    ['expiresInDays', '0'],
    ['expiresInDays', '91'],
    ['currentPassword', ''],
  ])('sends nothing when %s is %s', async (field, value) => {
    const { fixture, http, element } = await render();
    button(element, 'New token')!.click();
    fixture.detectChanges();
    fill(element, 'name', 'Claude');
    fill(element, 'currentPassword', 'Password1!');
    fill(element, field, value);

    button(element, 'Create token')!.click();

    http.expectNone((r) => r.method === 'POST');
  });

  it('shows a new token once', async () => {
    const { fixture, http, element } = await render([]);
    button(element, 'New token')!.click();
    fixture.detectChanges();
    fill(element, 'name', ' Cursor ');
    fill(element, 'currentPassword', 'Password1!');
    button(element, 'Create token')!.click();

    const request = http.expectOne((r) => r.method === 'POST' && r.url === '/api/McpTokens');
    expect(JSON.parse(request.request.body)).toEqual({
      name: 'Cursor',
      expiresInDays: 30,
      scopes: ['mcp:read'],
      campusIds: [],
      currentPassword: 'Password1!',
    });
    request.flush(blob({ id: TOKEN, token: 'ep_mcp_secret', expiresAt: token.expiresAt }));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('ep_mcp_secret');
    });
    button(element, 'Done')!.click();
    fixture.detectChanges();
    expect(element.textContent).not.toContain('ep_mcp_secret');
  });
});
