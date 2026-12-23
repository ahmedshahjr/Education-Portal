import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { AccessRight, API_BASE_URL, ModuleCode, UserType } from '../../web-api-client';
import { PersonPageComponent } from './person-page.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const PERSON = '0190f3a0-0000-7000-8000-000000000031';
const CNIC = '35202-1234567-1';
const MASKED = '*'.repeat(11) + '67-1';

/** The rights the signed-in user holds: View on the Staff module, and Unmask only when asked. */
const rights = (unmask: boolean) => ({
  modules: [
    {
      module: ModuleCode.Staff,
      rights: [
        { right: AccessRight.View, allCampuses: true, campusIds: [] },
        ...(unmask ? [{ right: AccessRight.Unmask, allCampuses: true, campusIds: [] }] : []),
      ],
    },
  ],
});

/** The person as the list returns it: the number is only ever masked. */
const person = {
  id: PERSON,
  firstName: 'Sara',
  lastName: 'Khan',
  userType: UserType.Teacher,
  identityDocument: 'Cnic',
  identityNumberMasked: MASKED,
};

/** Answers every request the edit page has waiting. Answers arrive as blobs, which the client reads asynchronously, so the caller polls. */
function answerPending(http: HttpTestingController): void {
  for (const request of http.match(() => true)) {
    const url = request.request.url;
    if (url.includes('/built-in') || url.includes('/CountryPacks/current')) {
      request.flush(null, { status: 204, statusText: 'No Content' });
    } else if (url === '/api/UserDetails' || url === '/api/UserDetails?') {
      request.flush(json([person]));
    } else {
      request.flush(json([]));
    }
  }
}

/** Opens the edit page of the person, with the signed-in user's rights loaded over the same HTTP boundary. */
async function openPage(unmask: boolean) {
  TestBed.configureTestingModule({
    imports: [PersonPageComponent],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideRouter([]),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: PERSON }) } } },
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  const rightsService = TestBed.inject(RightsService);
  const loaded = new Promise<void>((resolve) => rightsService.load().subscribe(() => resolve()));
  http.expectOne('/api/Users/me/rights').flush(json(rights(unmask)));
  await loaded;

  const fixture = TestBed.createComponent(PersonPageComponent);
  fixture.detectChanges();
  await vi.waitFor(() => {
    answerPending(http);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.mm-person-page__identity')).not.toBeNull();
  }, { timeout: 4000, interval: 20 });
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

describe('PersonPageComponent, identity number reveal (integration)', () => {
  it('shows the masked number, and the Show action only to a user with the Unmask right', async () => {
    const { element } = await openPage(true);

    expect(element.querySelector('.mm-person-page__identity-value')?.textContent?.trim()).toBe(MASKED);
    expect(element.querySelector('.mm-person-page__identity button')?.textContent?.trim()).toBe('Show');
  });

  it('shows the masked number with no action when the user lacks the Unmask right', async () => {
    const { element } = await openPage(false);

    expect(element.querySelector('.mm-person-page__identity-value')?.textContent?.trim()).toBe(MASKED);
    expect(element.querySelector('.mm-person-page__identity button')).toBeNull();
  });

  it('reveals the full number through the endpoint on Show, and masks it again on Hide without a request', async () => {
    const { element, fixture, http } = await openPage(true);

    (element.querySelector('.mm-person-page__identity button') as HTMLButtonElement).click();
    const request = http.expectOne({ method: 'POST', url: `/api/UserDetails/${PERSON}/identity-number/unmask` });
    request.flush(json(CNIC));
    // The generated client reads the body as text, which completes asynchronously.
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.mm-person-page__identity-value')?.textContent?.trim()).toBe(CNIC);
    }, { timeout: 4000 });

    expect(element.querySelector('.mm-person-page__identity button')?.textContent?.trim()).toBe('Hide');

    (element.querySelector('.mm-person-page__identity button') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(element.querySelector('.mm-person-page__identity-value')?.textContent?.trim()).toBe(MASKED);
    http.expectNone({ method: 'POST', url: `/api/UserDetails/${PERSON}/identity-number/unmask` });
  });
});
