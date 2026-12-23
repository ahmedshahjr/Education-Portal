import { ComponentFixture } from '@angular/core/testing';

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
