import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it } from 'vitest';
import { BrandingService } from '../../core/branding/branding.service';
import { VisibleNavigationService } from '../../core/layout/visible-navigation.service';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { HomePage } from './home.page';

describe('HomePage (UI-3.2)', () => {
  it('shows greeting and shortcuts without KPI cards for parent/student roles and never exposes signed-in email', () => {
    TestBed.configureTestingModule({
      imports: [HomePage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: API_BASE_URL, useValue: '' },
        {
          provide: BrandingService,
          useValue: {
            isMaster: signal(false),
            schoolName: signal('Demo Academy'),
            logoUrl: signal(null),
          },
        },
        {
          provide: RightsService,
          useValue: {
            isParent: signal(true),
            isStudent: signal(false),
            can: () => false,
          },
        },
        {
          provide: VisibleNavigationService,
          useValue: {
            destinations: signal([
              { id: 'home', label: 'Home', route: '/', icon: 'home', context: 'Home' },
              { id: 'fees', label: 'My fees', route: '/my-fees', icon: 'receipt', context: 'Portal' },
            ]),
          },
        },
      ],
    });

    const fixture = TestBed.createComponent(HomePage);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('app-dashboard-kpis')).toBeNull();
    expect(el.querySelectorAll('.mm-shortcut-link').length).toBe(1);
    expect(el.textContent).not.toContain('@');
    TestBed.inject(HttpTestingController).verify();
  });
});
