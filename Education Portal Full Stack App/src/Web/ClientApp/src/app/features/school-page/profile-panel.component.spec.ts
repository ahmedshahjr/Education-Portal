import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it } from 'vitest';
import { provideRights } from '../../shared/testing/form-test-helpers';
import { buttonWithText, json, until } from '../../shared/testing/http-test-helpers';
import { AccessRight, API_BASE_URL } from '../../web-api-client';
import { ProfilePanelComponent } from './profile-panel.component';

const empty = { tagline: '', about: '', genderPolicy: 'CoEducation', isPublished: false, showFeeOnPublicPage: true };
const written = { ...empty, tagline: 'Learning together', about: 'A school for everyone.', establishedYear: 1998, showFeeOnPublicPage: false };

async function render(profile: unknown, ...rights: AccessRight[]) {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: API_BASE_URL, useValue: '' }, provideRights(...rights)],
  });
  const fixture = TestBed.createComponent(ProfilePanelComponent);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  http.expectOne({ method: 'GET', url: '/api/SchoolProfile' }).flush(json(profile));
  const element = fixture.nativeElement as HTMLElement;
  await until(fixture, () => expect(element.querySelector('dl, .mm-sp__muted')).not.toBeNull());
  return { fixture, http, element };
}

describe('ProfilePanelComponent', () => {
  it('says that the page is not written yet, and does not offer to publish it', async () => {
    const { element } = await render(empty, AccessRight.Edit);

    expect(element.textContent).toContain('Draft');
    expect(element.textContent).toContain('has not been written yet');
    expect(buttonWithText(element, 'Publish')!.disabled).toBe(true);
    expect(element.querySelector('a')!.getAttribute('href')).toBe('/school-page/edit');
  });

  it('shows the written page and publishes it', async () => {
    const { fixture, http, element } = await render(written, AccessRight.Edit);
    for (const text of ['Learning together', 'A school for everyone.', '1998', 'Not shown on the public page']) {
      expect(element.textContent).toContain(text);
    }

    buttonWithText(element, 'Publish')!.click();
    http.expectOne((r) => r.method === 'POST' && r.url.startsWith('/api/SchoolProfile')).flush(null);

    await until(fixture, () => expect(buttonWithText(element, 'Take down')).toBeDefined());
    expect(element.textContent).toContain('Published');
  });

  it('keeps a published page published when taking it down is refused, and says why', async () => {
    const { fixture, http, element } = await render({ ...written, isPublished: true }, AccessRight.Edit);

    buttonWithText(element, 'Take down')!.click();
    http.expectOne((r) => r.method === 'POST').flush(json({ title: 'Conflict', status: 409, detail: 'Not now.' }), { status: 409, statusText: 'Conflict' });

    await until(fixture, () => expect(element.querySelector('[role="alert"]')).not.toBeNull());
    expect(buttonWithText(element, 'Take down')).toBeDefined();
  });

  it('only shows the page to someone without the Edit right', async () => {
    const { element } = await render(written, AccessRight.View);

    expect(element.textContent).toContain('Learning together');
    expect(element.querySelectorAll('a, button')).toHaveLength(0);
  });
});
