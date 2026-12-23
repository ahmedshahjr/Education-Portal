import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { FeeHeadsPage } from './fee-heads.page';
import { FEE_HEAD_CODE_MAX_LENGTH } from './fee-heads.logic';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const tuition = { id: 'head-1', code: 'TUITION', name: 'Tuition', taxClassification: 'ZeroRated', isActive: true };

describe('FeeHeadsPage (integration)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<FeeHeadsPage>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [FeeHeadsPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(FeeHeadsPage);
  });

  afterEach(() => http.verify());

  it('shows the fee heads with their tax classification in words', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([tuition]));

    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('TUITION');
      expect(element.textContent).toContain('Zero-rated');
    });
  });

  it('refuses a code longer than the server limit before any request is sent', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([]));

    const page = fixture.componentInstance;
    page.form.controls.code.setValue('X'.repeat(FEE_HEAD_CODE_MAX_LENGTH + 1));
    page.form.controls.name.setValue('Lab');
    page.add();

    expect(page.form.controls.code.invalid).toBe(true);
    http.expectNone('/api/FeeHeads');
  });

  it('deactivates an active fee head without deleting it, then reloads the list', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([tuition]));
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('TUITION');
    });

    Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Deactivate')!.click();

    const update = http.expectOne('/api/FeeHeads/head-1');
    expect(update.request.method).toBe('PUT');
    expect(JSON.parse(update.request.body as string)).toEqual(expect.objectContaining({ feeHeadId: 'head-1', isActive: false }));
    update.flush(null);
    (await vi.waitFor(() => http.expectOne('/api/FeeHeads'))).flush(json([{ ...tuition, isActive: false }]));
  });

  it('edits the name of a fee head and keeps its code', async () => {
    fixture.detectChanges();
    http.expectOne('/api/FeeHeads').flush(json([tuition]));
    const element = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('TUITION');
    });

    Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Edit')!.click();
    fixture.detectChanges();
    fixture.componentInstance.editForm.controls.name.setValue('Tuition fee');
    Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Save changes')!.click();

    const update = http.expectOne('/api/FeeHeads/head-1');
    expect(JSON.parse(update.request.body as string)).toEqual(expect.objectContaining({ name: 'Tuition fee', isActive: true }));
    update.flush(null);
    (await vi.waitFor(() => http.expectOne('/api/FeeHeads'))).flush(json([]));
  });
});
