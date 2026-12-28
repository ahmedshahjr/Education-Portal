import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../../web-api-client';
import { StudentLoginComponent } from './student-login.component';

const setup = () => {
  TestBed.configureTestingModule({
    imports: [StudentLoginComponent],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(StudentLoginComponent);
  fixture.componentRef.setInput('studentId', 'stu-1');
  fixture.detectChanges();
  return { fixture, http: TestBed.inject(HttpTestingController), element: fixture.nativeElement as HTMLElement };
};

const fill = (element: HTMLElement, name: string, value: string) => {
  const input = element.querySelector<HTMLInputElement>(`[formcontrolname="${name}"]`)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
};

const submit = (element: HTMLElement) => element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

describe('StudentLoginComponent', () => {
  it('sends nothing for a short password', () => {
    const { http, element } = setup();
    fill(element, 'email', 'ali@school.test');
    fill(element, 'oneTimePassword', 'short');
    submit(element);
    http.expectNone(() => true);
  });

  it('creates the login and says so', async () => {
    const { fixture, http, element } = setup();
    fill(element, 'email', 'ali@school.test');
    fill(element, 'oneTimePassword', 'x'.repeat(15));
    submit(element);
    http.expectOne('/api/UserDetails/stu-1/login').flush(new Blob(), { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('[role="status"]')?.textContent).toContain('Login created');
    });
  });
});
