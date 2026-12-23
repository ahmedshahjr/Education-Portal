import { Type } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';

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
  await new Promise((resolve) => setTimeout(resolve, 20));
  fixture.detectChanges();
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
