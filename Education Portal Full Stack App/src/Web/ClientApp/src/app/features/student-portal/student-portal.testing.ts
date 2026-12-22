import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { expect, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';

/** A JSON response body as the HTTP testing controller flushes it (EDP-64 student screens). */
export const jsonBody = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

/** Configures the testing module for a student screen: real HttpClient, no real network, a blank API base. */
export function configureStudentPortalTesting(): void {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
}

/** Waits until the screen shows the text. The page loads after the HTTP response is flushed, so the check retries (EDP-64 screens). */
export async function expectScreenToShow(fixture: ComponentFixture<unknown>, text: string): Promise<void> {
  const element = fixture.nativeElement as HTMLElement;
  await vi.waitFor(async () => {
    await fixture.whenStable();
    fixture.detectChanges();
    expect(element.textContent).toContain(text);
  });
}
