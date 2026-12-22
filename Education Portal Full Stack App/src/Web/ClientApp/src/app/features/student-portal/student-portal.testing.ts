import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../../web-api-client';

/** A JSON response body as the HTTP testing controller flushes it (EDP-64 student screens). */
export const jsonBody = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

/** Configures the testing module for a student screen: real HttpClient, no real network, a blank API base. */
export function configureStudentPortalTesting(): void {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
}
