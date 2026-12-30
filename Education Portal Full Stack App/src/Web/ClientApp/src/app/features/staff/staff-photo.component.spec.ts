import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL, StaffProfileDto } from '../../web-api-client';
import { STAFF_PHOTO_MAX_BYTES, StaffPhotoComponent } from './staff-photo.component';

const setup = (photoVersion: string | undefined, canEdit = true) => {
  TestBed.configureTestingModule({
    imports: [StaffPhotoComponent],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: RightsService, useValue: { can: () => canEdit } },
    ],
  });
  const fixture = TestBed.createComponent(StaffPhotoComponent);
  fixture.componentRef.setInput('profile', new StaffProfileDto({ id: 'staff-1', firstName: 'Hina', lastName: 'Khan', photoVersion }));
  fixture.detectChanges();
  return { fixture, http: TestBed.inject(HttpTestingController), element: fixture.nativeElement as HTMLElement };
};

const choose = (element: HTMLElement, file: File) => {
  const input = element.querySelector('input[type="file"]')!;
  Object.defineProperty(input, 'files', { value: [file], configurable: true });
  input.dispatchEvent(new Event('change'));
};

describe('StaffPhotoComponent', () => {
  it('shows initials without a photo and the versioned image with one', () => {
    expect(setup(undefined).element.textContent).toContain('HK');

    TestBed.resetTestingModule();
    const image = setup('abc123').element.querySelector('img')!;
    expect(image.getAttribute('src')).toBe('/api/StaffProfiles/staff-1/photo?v=abc123');
    expect(image.alt).toBe('Hina Khan');
  });

  it('refuses a wrong type or an oversized file before any request', () => {
    const { fixture, http, element } = setup(undefined);

    choose(element, new File(['x'], 'a.gif', { type: 'image/gif' }));
    choose(element, new File([new Uint8Array(STAFF_PHOTO_MAX_BYTES + 1)], 'a.png', { type: 'image/png' }));
    fixture.detectChanges();

    expect(element.textContent).toContain('at most 2 MB');
    http.expectNone('/api/StaffProfiles/staff-1/photo');
  });

  it('uploads a chosen image and tells the page to reload', () => {
    const { fixture, http, element } = setup(undefined);
    const changed = vi.fn();
    fixture.componentInstance.changed.subscribe(changed);

    choose(element, new File(['png'], 'a.png', { type: 'image/png' }));
    const request = http.expectOne('/api/StaffProfiles/staff-1/photo');
    expect(request.request.method).toBe('PUT');
    expect((request.request.body as FormData).get('file')).toBeTruthy();
    request.flush(null);

    return vi.waitFor(() => expect(changed).toHaveBeenCalled());
  });

  it('asks before it removes the photo', async () => {
    const { fixture, http, element } = setup('abc123');
    const changed = vi.fn();
    fixture.componentInstance.changed.subscribe(changed);

    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Remove photo'))!.click();
    await vi.waitFor(() => expect(document.querySelector('.mm-confirm__item')?.textContent).toBe('Hina Khan'));
    http.expectNone('/api/StaffProfiles/staff-1/photo');
    document.querySelector<HTMLButtonElement>('mat-dialog-container .mm-btn-danger')!.click();

    const request = await vi.waitFor(() => http.expectOne('/api/StaffProfiles/staff-1/photo'));
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
    await vi.waitFor(() => expect(changed).toHaveBeenCalled());
  });

  it('offers no upload to a viewer', () => {
    const { element } = setup('abc123', false);

    expect(element.querySelector('button')).toBeNull();
  });
});
