import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { MatSelectHarness } from '@angular/material/select/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { answerConfirm, dialogClosed, dialogErrors, openedDialog, removeOverlays, saveDialog } from '../../shared/testing/open-dialog';
import { API_BASE_URL } from '../../web-api-client';
import { ClearanceRequirementsComponent } from './clearance-requirements.component';

const URL = '/api/CountryPacks/AE/clearance-requirements';
const blob = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const workPermit = { id: 'r1', type: 'WorkPermit', track: 'NonTeaching', department: 'Transport' };

const settle = async (fixture: ComponentFixture<unknown>) => {
  await fixture.whenStable();
  // The client reads every response body from a Blob, which takes a few turns of the event loop.
  await new Promise((resolve) => setTimeout(resolve, 30));
  fixture.detectChanges();
};

const setup = async (rows: unknown[] = [workPermit]) => {
  TestBed.configureTestingModule({
    imports: [ClearanceRequirementsComponent],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
    ],
  });
  const fixture = TestBed.createComponent(ClearanceRequirementsComponent);
  fixture.componentRef.setInput('code', 'AE');
  fixture.detectChanges();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne(URL).flush(blob(rows));
  await settle(fixture);
  return { fixture, http, component: fixture.componentInstance, element: fixture.nativeElement as HTMLElement };
};

describe('ClearanceRequirementsComponent', () => {
  afterEach(removeOverlays);

  it('lists the requirements with translated labels', async () => {
    const { element } = await setup();

    expect(element.textContent).toContain('Work permit');
    expect(element.textContent).toContain('Non-teaching');
    expect(element.textContent).toContain('Transport');
  });

  it('opens the add form in a dialog that knows what is required now, and reads the list again after a save', async () => {
    const { fixture, http, element } = await setup([]);
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Add requirement'))!.click();
    await openedDialog();
    saveDialog();
    expect(dialogErrors()).toBe('Choose a clearance.');

    const type = (await TestbedHarnessEnvironment.documentRootLoader(fixture).getAllHarnesses(MatSelectHarness.with({ ancestor: 'mat-dialog-container' })))[0];
    await type.open();
    await type.clickOptions({ text: 'Medical fitness certificate' });
    saveDialog();

    const request = http.expectOne((r) => r.method === 'POST' && r.url === URL);
    expect(JSON.parse(request.request.body as string)).toEqual({ type: 'MedicalFitness' });
    request.flush(blob('r2'));
    await vi.waitFor(() => http.expectOne(URL).flush(blob([])));
  });

  it('removes a requirement after the confirmation', async () => {
    const { fixture, http, element } = await setup();

    element.querySelector<HTMLButtonElement>('button[aria-label="Remove Work permit"]')!.click();
    await answerConfirm('Work permit', true);

    (await vi.waitFor(() => http.expectOne((r) => r.method === 'DELETE' && r.url === `${URL}/r1`))).flush(blob(null));
    await settle(fixture);
    http.expectOne(URL).flush(blob([]));
  });

  it('keeps the requirement when the confirmation is cancelled', async () => {
    const { http, element } = await setup();

    element.querySelector<HTMLButtonElement>('button[aria-label="Remove Work permit"]')!.click();
    await answerConfirm('Work permit', false);
    await dialogClosed();

    expect(() => http.verify()).not.toThrow();
  });

  it('shows a load error with a retry', async () => {
    TestBed.configureTestingModule({
      imports: [ClearanceRequirementsComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    const fixture = TestBed.createComponent(ClearanceRequirementsComponent);
    fixture.componentRef.setInput('code', 'AE');
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne(URL).flush(blob({}), { status: 500, statusText: 'Server Error' });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect((fixture.nativeElement as HTMLElement).textContent).toContain('could not be loaded');
    });
  });
});
