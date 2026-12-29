import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { BrandingService } from '../../core/branding/branding.service';
import { PublicSitePage } from './public-site.page';
import { PublicSiteStore } from './public-site.store';

const SITE = {
  schoolName: 'Greenfield School',
  tagline: 'Learning with care',
  about: 'A school for boys and girls.',
  establishedYear: 1990,
  genderPolicy: 'CoEducation',
  visitingHours: 'Monday to Friday',
  virtualTourUrl: null,
  campuses: [{ id: '0190a000-0000-7000-8000-000000000001', name: 'Main campus', address: '12 Main Road', website: null, phones: ['+92 21 1234567'] }],
  curricula: ['Cambridge'],
  facilities: [{ kind: 'Transport', description: 'Buses cover 12 routes' }],
  classOfferings: [],
  photos: [],
};

describe('PublicSitePage', () => {
  function setup(site: object | null) {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    // The guard loads the page before it renders; the test fills the store the same way.
    TestBed.inject(PublicSiteStore).site.set(site as never);
    const fixture = TestBed.createComponent(PublicSitePage);
    fixture.detectChanges();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  it('shows the published school, its campuses and an apply-now form', () => {
    const { element } = setup(SITE);

    expect(element.querySelector('h1')?.textContent).toContain('Greenfield School');
    expect(element.textContent).toContain('Main campus');
    expect(element.textContent).toContain('Buses cover 12 routes');
    expect(element.querySelector('#apply')).not.toBeNull();
  });

  it('shows each campus phone number as a call link', () => {
    const { element } = setup(SITE);

    expect(element.querySelector('a[href="tel:+92 21 1234567"]')?.textContent).toContain('+92 21 1234567');
  });

  it("shows the school's logo once one is uploaded", () => {
    const { fixture, element } = setup(SITE);
    expect(element.querySelector('.mm-public-logo')).toBeNull();

    const branding = TestBed.inject(BrandingService);
    branding.load().subscribe();
    TestBed.inject(HttpTestingController)
      .expectOne((r) => r.url.startsWith('/api/Branding'))
      .flush(new Blob([JSON.stringify({ schoolName: 'Greenfield School', isMaster: false, logoVersion: 'v1' })], { type: 'application/json' }));

    return vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('.mm-public-logo')?.getAttribute('src')).toContain('v=v1');
    });
  });

  it('shows the gallery photos, each with its caption as the text alternative', () => {
    const { element } = setup({
      ...SITE,
      photos: [{ id: 'photo-1', kind: 'Campus', caption: 'Front gate', contentType: 'image/png', version: 'v1' }],
    });

    const image = element.querySelector<HTMLImageElement>('.mm-public-gallery img');
    expect(image?.getAttribute('src')).toBe('/api/PublicSite/photos/photo-1');
    expect(image?.getAttribute('alt')).toBe('Front gate');
  });

  it('shows no gallery when the school has no photos', () => {
    const { element } = setup(SITE);

    expect(element.querySelector('.mm-public-gallery')).toBeNull();
  });

  it('says the page is unavailable when the school has not published', () => {
    const { element } = setup(null);

    expect(element.querySelector('h1')).toBeNull();
    expect(element.textContent).toContain('not available');
  });

  it('sends nothing until the form is complete and the consent is ticked', () => {
    const { element } = setup(SITE);

    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    TestBed.inject(HttpTestingController).expectNone('/api/PublicSite/enquiries');
  });

  it('refuses a child outside 3 to 30 years old and sends nothing', () => {
    const { fixture, element } = setup(SITE);
    const component = fixture.componentInstance as unknown as {
      form: { controls: { dateOfBirth: { errors: unknown } }; patchValue: (value: object) => void };
    };
    component.form.patchValue({ dateOfBirth: new Date(new Date().getFullYear() - 2, 0, 1) });
    fixture.detectChanges();

    expect(component.form.controls.dateOfBirth.errors).toEqual({ childAge: true });
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    fixture.detectChanges();

    expect(element.textContent).toContain('The child must be 3 to 30 years old');
    TestBed.inject(HttpTestingController).expectNone('/api/PublicSite/enquiries');
  });

  it('sends the enquiry with consent and shows its reference', async () => {
    const { fixture, element } = setup(SITE);
    const component = fixture.componentInstance as unknown as {
      form: { patchValue: (value: object) => void };
    };
    component.form.patchValue({
      campusId: SITE.campuses[0].id,
      childName: 'Ali Khan',
      dateOfBirth: new Date(new Date().getFullYear() - 8, 4, 1),
      parentName: 'Sara Khan',
      phone: '+92 21 1234567',
      email: 'sara@example.com',
      consent: true,
    });
    fixture.detectChanges();

    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();

    const http = TestBed.inject(HttpTestingController);
    const request = http.expectOne('/api/PublicSite/enquiries');
    expect(request.request.method).toBe('POST');
    expect(JSON.parse(request.request.body as string)).toMatchObject({
      campusId: SITE.campuses[0].id,
      childName: 'Ali Khan',
      consentAccepted: true,
    });
    request.flush(new Blob(['"0190a000-0000-7000-8000-000000000009"'], { type: 'application/json' }));

    await vi.waitFor(() => expect(element.querySelector('[role="status"]')?.textContent).toContain('0190a000-0000-7000-8000-000000000009'));
  });
});
