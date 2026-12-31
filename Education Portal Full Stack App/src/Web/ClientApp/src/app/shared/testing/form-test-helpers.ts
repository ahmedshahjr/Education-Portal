import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef, Component, Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormGroup } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { expect, vi } from 'vitest';
import { routes } from '../../app.routes';
import { ModulesService } from '../../core/modules/modules.service';
import { RightsService } from '../../core/rights/rights.service';
import { AccessRight, API_BASE_URL, ModuleCode } from '../../web-api-client';
import { dialogRefStub } from './dialog-ref-stub';

const ALL_RIGHTS = Object.values(AccessRight);

/** The signed-in user has exactly these rights, in every module. */
export const provideRights = (...rights: readonly AccessRight[]) => ({
  provide: RightsService,
  useValue: { can: (_: unknown, right: AccessRight) => rights.includes(right) },
});

const http = () => [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }];

function drawn<T>(component: Type<T>) {
  const fixture = TestBed.createComponent(component);
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  return {
    fixture,
    element,
    http: TestBed.inject(HttpTestingController),
    form: (fixture.componentInstance as unknown as { form: FormGroup }).form,
    /** Presses Save, as the user does. */
    submit: () => {
      fixture.detectChanges();
      element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
      fixture.detectChanges();
    },
    /** Every message the form shows now. */
    messages: () => [...element.querySelectorAll('mat-error, [role="alert"]')].map((node) => node.textContent!.trim()),
  };
}

/** Draws a form dialog on its own, with its real services; only the HTTP requests are answered by the test. */
export function renderFormDialog<T>(component: Type<T>, data: unknown) {
  const ref = dialogRefStub();
  TestBed.configureTestingModule({
    providers: [...http(), { provide: MAT_DIALOG_DATA, useValue: data }, { provide: MatDialogRef, useValue: ref }],
  });
  return { ...drawn(component), close: ref.close };
}

/** Draws a form page as its route opens it, with a spy on where it goes next. */
export function renderFormPage<T>(component: Type<T>, route: { params?: Record<string, string>; query?: Record<string, string> } = {}, rights: readonly AccessRight[] = ALL_RIGHTS) {
  const snapshot = { paramMap: convertToParamMap(route.params ?? {}), queryParamMap: convertToParamMap(route.query ?? {}) };
  TestBed.configureTestingModule({
    providers: [...http(), provideRouter([]), { provide: ActivatedRoute, useValue: { snapshot } }, provideRights(...rights)],
  });
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  return { ...drawn(component), navigate };
}

const buttonIn = (root: ParentNode, text: string) => [...root.querySelectorAll('button')].find((button) => button.textContent?.trim() === text)!;

/** The question that is open now, or null. */
export const openQuestion = () => document.querySelector<HTMLElement>('app-confirm-dialog');

/** Waits for the question that names `item`, then presses the button `answer` in it. */
export async function answerQuestion(item: string, answer: string): Promise<void> {
  await vi.waitFor(() => expect(openQuestion()?.textContent).toContain(item));
  buttonIn(openQuestion()!, answer).click();
  await vi.waitFor(() => expect(openQuestion()).toBeNull());
}

/** Presses Cancel in a dialog with typed changes: it must ask first, and stay open on Keep editing. */
export async function expectCancelToAsk(dialog: { element: HTMLElement; form: FormGroup; close: ReturnType<typeof vi.fn> }): Promise<void> {
  dialog.form.markAsDirty();
  buttonIn(dialog.element, 'Cancel').click();
  await answerQuestion('Leave without saving?', 'Keep editing');
  expect(dialog.close).not.toHaveBeenCalled();
}

/** Waits for the form dialog a list screen has opened. */
export async function openedDialog(selector: string): Promise<HTMLElement> {
  return vi.waitFor(() => {
    TestBed.inject(ApplicationRef).tick();
    const dialog = document.querySelector<HTMLElement>(`mat-dialog-container ${selector}`);
    expect(dialog).not.toBeNull();
    return dialog!;
  });
}

@Component({ template: '' })
class ScreenStub {
  hasUnsavedChanges = () => true;
}

/** Opens a screen of `app.routes.ts` with its real guards, drawn as an empty screen that has unsaved changes. */
export async function visitRoute(path: string, module: ModuleCode, rights: readonly AccessRight[], modulesOn: readonly ModuleCode[] = [module]): Promise<Router> {
  const layout = routes.find((route) => route.path === '' && route.children !== undefined);
  const { canActivate, canDeactivate } = layout!.children!.find((route) => route.path === path)!;
  TestBed.configureTestingModule({
    providers: [
      ...http(),
      provideRights(...rights),
      provideRouter([
        { path: 'access-denied', component: ScreenStub },
        { path: 'other', component: ScreenStub },
        { path, canActivate, canDeactivate, component: ScreenStub },
      ]),
    ],
  });
  TestBed.inject(ModulesService).set([...modulesOn]);
  await RouterTestingHarness.create();
  const router = TestBed.inject(Router);
  await router.navigateByUrl(`/${path.replace(/:\w+/g, '1')}`);
  return router;
}

/**
 * The three checks of every form route: it needs its right and its module, and asks before typed changes are lost. `alsoOn`
 * names another module the route needs.
 */
export async function expectFormRoute(path: string, module: ModuleCode, right: AccessRight, alsoOn: readonly ModuleCode[] = []): Promise<void> {
  const others = ALL_RIGHTS.filter((other) => other !== right);
  expect((await visitRoute(path, module, others, [module, ...alsoOn])).url).toBe('/access-denied');
  TestBed.resetTestingModule();
  expect((await visitRoute(path, module, ALL_RIGHTS, [])).url).toBe('/access-denied');
  TestBed.resetTestingModule();

  const router = await visitRoute(path, module, [right], [module, ...alsoOn]);
  const opened = `/${path.replace(/:\w+/g, '1')}`;
  expect(router.url).toBe(opened);
  const leaving = router.navigateByUrl('/other');
  await answerQuestion('Leave without saving?', 'Keep editing');
  await leaving;
  expect(router.url).toBe(opened);
}
