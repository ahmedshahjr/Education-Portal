import { API_BASE_URL } from '../../web-api-client';
import { RightsService } from '../../core/rights/rights.service';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { HttpRequest, provideHttpClient } from '@angular/common/http';
import { Provider, Type } from '@angular/core';
import { provideRouter } from '@angular/router';
import { expect, vi } from 'vitest';

/** A JSON response body, as the generated client reads it. */
export const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

/** The signed-in user's rights in one module, on every campus, in the shape `/api/Users/me/rights` returns. */
export function moduleRights(module: string, ...grants: string[]) {
  return {
    modules: [{ module, rights: grants.map((right) => ({ right, allCampuses: true, campusIds: [] })) }],
    isParent: false,
  };
}

/** The generated client reads each response asynchronously; let that finish, then draw the screen. */
export async function settle(fixture: ComponentFixture<unknown>): Promise<void> {
  await fixture.whenStable();
  // Wait until the screen stops changing, so data that arrives a few ticks late is drawn before the test looks.
  let last = '';
  let quiet = 0;
  for (let tick = 0; tick < 200 && quiet < 5; tick++) {
    await new Promise((resolve) => setTimeout(resolve, 10));
    fixture.detectChanges();
    const now = (fixture.nativeElement.textContent as string) ?? '';
    quiet = now === last ? quiet + 1 : 0;
    last = now;
  }
  fixture.detectChanges();
}

/** Waits until one request matching `match` has been sent, then returns it (the request is not flushed). */
export async function expectRequestEventually(http: HttpTestingController, match: (r: HttpRequest<unknown>) => boolean): Promise<TestRequest> {
  for (let tick = 0; tick < 200; tick++) {
    try {
      return http.expectOne(match);
    } catch {
      await new Promise((resolve) => setTimeout(resolve, 10));
    }
  }
  return http.expectOne(match);
}

/** The button whose text is exactly `text`, or undefined when the screen does not show it. */
export function buttonWithText(element: HTMLElement, text: string): HTMLButtonElement | undefined {
  return Array.from(element.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent?.trim() === text);
}

/**
 * Mounts a page as the user with the rights of one module, then answers the requests the page makes. `answer` flushes each of them
 * once the rights are loaded, and the page is drawn when the answers are in.
 */
export async function mountWithRights<T>(
  component: Type<T>,
  module: string,
  grants: string[],
  answer: (http: HttpTestingController) => void,
): Promise<{ fixture: ComponentFixture<T>; http: HttpTestingController }> {
  TestBed.configureTestingModule({
    providers: [{ provide: API_BASE_URL, useValue: '' }, provideHttpClient(), provideHttpClientTesting()],
  });
  TestBed.inject(RightsService).load().subscribe();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/Users/me/rights').flush(json(moduleRights(module, ...grants)));
  await new Promise((resolve) => setTimeout(resolve, 20));
  const fixture = TestBed.createComponent(component);
  fixture.detectChanges();
  answer(http);
  await settle(fixture);
  return { fixture, http };
}

/** The text of every button on the screen, in the order they are drawn. */
export function buttonLabels(fixture: ComponentFixture<unknown>): (string | undefined)[] {
  return Array.from(fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>).map((b) => b.textContent?.trim());
}

/** All the text the screen shows. */
export function screenText(fixture: ComponentFixture<unknown>): string {
  return fixture.nativeElement.textContent as string;
}

/** Mounts an `:id` page on the given record. Nothing is answered: the test answers the requests itself. */
export function mountProfile<T>(component: Type<T>, id: string, providers: Provider[] = []) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }, ...providers],
  });
  const fixture = TestBed.createComponent(component);
  fixture.componentRef.setInput('id', id);
  fixture.detectChanges();
  const http = TestBed.inject(HttpTestingController);
  const element = fixture.nativeElement as HTMLElement;
  return { fixture, http, element };
}

/** Redraws the screen until `check` passes, for data that arrives after a few ticks. */
export async function until(fixture: ComponentFixture<unknown>, check: () => void): Promise<void> {
  await vi.waitFor(() => {
    fixture.detectChanges();
    check();
  });
}

/** Opens the tab with this label and draws it: a tab's content is created only when it is first shown. */
export async function openTab(fixture: ComponentFixture<unknown>, label: string): Promise<void> {
  const element = fixture.nativeElement as HTMLElement;
  const tab = Array.from(element.querySelectorAll<HTMLElement>('[role="tab"]')).find((item) => item.textContent?.trim() === label)!;
  tab.click();
  await until(fixture, () => expect(element.querySelector(`#${tab.getAttribute('aria-controls')}`)?.children[0]?.children.length).toBeGreaterThan(0));
}
