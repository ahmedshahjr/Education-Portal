import { ApplicationRef, Component, ElementRef, inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';
import { provideRouter, Router, RouterOutlet } from '@angular/router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { readyToSave } from './form-checks';
import { FORM_DIALOG, FormDialogComponent } from './form-dialog.component';
import { FormPageComponent } from './form-page.component';
import { FormSectionComponent } from './form-section.component';
import { HasUnsavedChanges, unsavedChangesGuard } from './unsaved-changes.guard';

const nameForm = () => new FormGroup({ name: new FormControl('', Validators.required), note: new FormControl('') });

@Component({
  imports: [ReactiveFormsModule, FormDialogComponent],
  template: `<form [formGroup]="form" (ngSubmit)="saved()"><app-form-dialog heading="Add a route" [form]="form"><input formControlName="name" /></app-form-dialog></form>`,
})
class RouteDialog {
  readonly form = nameForm();
  readonly saved = vi.fn();
}

@Component({
  imports: [ReactiveFormsModule, FormPageComponent, FormSectionComponent],
  template: `<form [formGroup]="form" (ngSubmit)="save()">
    <app-form-page heading="Add a vehicle" [form]="form" [errors]="['The plate is taken.']">
      <app-form-section heading="Vehicle"><input formControlName="name" /></app-form-section>
    </app-form-page>
  </form>`,
})
class VehiclePage implements HasUnsavedChanges {
  readonly form = nameForm();
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  readonly sent = vi.fn();
  save() {
    if (readyToSave(this.form, this.host)) {
      this.sent();
    }
  }
  hasUnsavedChanges = () => this.form.dirty;
}

@Component({ template: 'Other screen' })
class OtherScreen {}

@Component({ imports: [RouterOutlet], template: '<router-outlet />' })
class Shell {}

const settle = () => TestBed.inject(ApplicationRef).whenStable();
const buttonIn = (root: ParentNode, text: string) => [...root.querySelectorAll('button')].find((b) => b.textContent?.trim() === text)!;
const question = () => document.querySelector<HTMLElement>('app-confirm-dialog');

afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((overlay) => overlay.remove()));

describe('form dialog', () => {
  const open = async () => {
    const closed = vi.fn();
    const ref: MatDialogRef<RouteDialog> = TestBed.inject(MatDialog).open(RouteDialog, FORM_DIALOG);
    ref.afterClosed().subscribe(closed);
    await settle();
    return { ref, closed, element: document.querySelector<HTMLElement>('app-form-dialog')! };
  };

  it('starts on the first field', async () => {
    const { element } = await open();

    await vi.waitFor(() => expect(document.activeElement).toBe(element.querySelector('input')));
  });

  it('closes at once when nothing was typed', async () => {
    const { closed, element } = await open();

    buttonIn(element, 'Cancel').click();

    await vi.waitFor(() => expect(closed).toHaveBeenCalledOnce());
    expect(question()).toBeNull();
  });

  it('asks before a click outside loses typed changes, and stays open on Keep editing', async () => {
    const { ref, closed, element } = await open();
    ref.componentInstance.form.controls.name.markAsDirty();

    document.querySelector<HTMLElement>('.cdk-overlay-backdrop')!.click();
    await vi.waitFor(() => expect(question()?.textContent).toContain('Leave without saving?'));
    buttonIn(question()!, 'Keep editing').click();
    await vi.waitFor(() => expect(question()).toBeNull());
    expect(closed).not.toHaveBeenCalled();

    buttonIn(element, 'Cancel').click();
    await vi.waitFor(() => expect(question()?.textContent).toContain('Discard changes'));
    buttonIn(question()!, 'Discard changes').click();
    await vi.waitFor(() => expect(closed).toHaveBeenCalledOnce());
  });

  it('submits the form of the dialog with Save', async () => {
    const { ref, element } = await open();

    buttonIn(element, 'Save').click();

    expect(ref.componentInstance.saved).toHaveBeenCalledOnce();
  });
});

describe('form page', () => {
  const visit = async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'form', component: VehiclePage, canDeactivate: [unsavedChangesGuard] },
          { path: 'other', component: OtherScreen },
        ]),
      ],
    });
    const fixture = TestBed.createComponent(Shell);
    document.body.append(fixture.nativeElement);
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/form');
    await fixture.whenStable();
    const page = fixture.debugElement.query((node) => node.componentInstance instanceof VehiclePage).componentInstance as VehiclePage;
    return { fixture, router, page, element: fixture.nativeElement as HTMLElement };
  };

  it('shows the server message and says what is not saved yet', async () => {
    const { fixture, page, element } = await visit();
    expect(element.querySelector('[role="alert"]')!.textContent).toContain('The plate is taken.');
    expect(element.querySelector('[role="status"]')!.textContent).toBe('No changes yet');

    const input = element.querySelector('input')!;
    input.value = 'A';
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();

    expect(element.querySelector('[role="status"]')!.textContent).toBe('Unsaved changes');
    expect(page.form.dirty).toBe(true);
  });

  it('sends nothing for a wrong form, counts the wrong fields and moves to the first one', async () => {
    const { fixture, page, element } = await visit();

    buttonIn(element, 'Save').click();
    await fixture.whenStable();

    expect(page.sent).not.toHaveBeenCalled();
    expect(element.querySelector('[role="status"]')!.textContent).toBe('Fields that need attention: 1');
    await vi.waitFor(() => expect(document.activeElement).toBe(element.querySelector('input')));
  });

  it('asks before it is left with unsaved changes', async () => {
    const { router, page } = await visit();
    page.form.controls.name.markAsDirty();

    const stay = router.navigateByUrl('/other');
    await vi.waitFor(() => expect(question()?.textContent).toContain('Keep editing'));
    buttonIn(question()!, 'Keep editing').click();
    await stay;
    expect(router.url).toBe('/form');

    page.form.markAsPristine();
    await router.navigateByUrl('/other');
    expect(router.url).toBe('/other');
  });
});
