import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { McpAccessPage } from './mcp-access.page';

const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const SCHOOL = '0190f3a0-0000-7000-8000-000000000060';

describe('McpAccessPage', () => {
  it('lists the schools and switches the portal on', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(McpAccessPage);
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http
      .expectOne('/api/McpSettings/platform')
      .flush(blob({ globalEnabled: false, schools: [{ schoolId: SCHOOL, name: 'Green School', schoolEnabled: true, blocked: false }] }));
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('Green School');
    });

    element.querySelector<HTMLButtonElement>('mat-slide-toggle button')!.click();

    const request = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/McpSettings/platform');
    expect(JSON.parse(request.request.body)).toEqual({ enabled: true });
  });
});
