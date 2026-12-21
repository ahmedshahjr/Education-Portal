import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { FeeHeadsPage } from './fee-heads.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const HEADS_URL = '/api/FeeHeads';

const TUITION = { id: 'head-1', code: 'TUITION', name: 'Tuition', taxClassification: 'ZeroRated', isActive: true };

/** The signed-in user's rights in the Fees module, on every campus. */
function rights(...grants: string[]) {
  return {
    modules: [{ module: 'Fees', rights: grants.map((right) => ({ right, allCampuses: true, campusIds: [] })) }],
    isParent: false,
  };
}

/** Blob responses resolve asynchronously, so wait for them before reading the page. */
async function settle(fixture: ComponentFixture<FeeHeadsPage>): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve, 20));
  fixture.detectChanges();
}

async function render(grants: string[], heads: unknown[] = [TUITION]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  TestBed.inject(RightsService).load().subscribe();
  const http = TestBed.inject(HttpTestingController);
  http.expectOne('/api/Users/me/rights').flush(json(rights(...grants)));
  await new Promise((resolve) => setTimeout(resolve, 20));
  const fixture: ComponentFixture<FeeHeadsPage> = TestBed.createComponent(FeeHeadsPage);
  fixture.detectChanges();
  http.expectOne(HEADS_URL).flush(json(heads));
  await settle(fixture);
  return { fixture, http };
}

describe('FeeHeadsPage (integration)', () => {
  it('lists the school fee heads with their tax classification', async () => {
    const { fixture, http } = await render(['View']);

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('TUITION');
    expect(text).toContain('Zero rated');
    http.verify();
  });

  it('hides the add form from a user without the Create right', async () => {
    const { fixture, http } = await render(['View']);

    expect(fixture.nativeElement.querySelector('form')).toBeNull();
    http.verify();
  });

  it('does not send a create request while the code is blank', async () => {
    const { fixture, http } = await render(['View', 'Create']);

    fixture.componentInstance['add']();

    expect(fixture.componentInstance['form'].invalid).toBe(true);
    http.expectNone({ method: 'POST', url: HEADS_URL });
    http.verify();
  });

  it('sends the new fee head to the server and reloads the list', async () => {
    const { fixture, http } = await render(['View', 'Create']);
    fixture.componentInstance['form'].setValue({ code: 'LAB', name: 'Lab fee', taxClassification: 'Exempt' as never });

    fixture.componentInstance['add']();

    const create = http.expectOne({ method: 'POST', url: HEADS_URL });
    expect(JSON.parse(create.request.body as string)).toMatchObject({ code: 'LAB', name: 'Lab fee', taxClassification: 'Exempt' });
    create.flush(json('head-2'));
    await settle(fixture);
    http.expectOne(HEADS_URL).flush(json([TUITION, { ...TUITION, id: 'head-2', code: 'LAB', name: 'Lab fee' }]));
    await settle(fixture);
    expect(fixture.nativeElement.textContent as string).toContain('Lab fee');
    http.verify();
  });
});
