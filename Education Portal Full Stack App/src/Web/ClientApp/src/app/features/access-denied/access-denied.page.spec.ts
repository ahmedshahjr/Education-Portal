import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it } from 'vitest';
import { AccessDeniedPage } from './access-denied.page';

describe('AccessDeniedPage (integration)', () => {
  it('tells the user the page is not available, with a way back home', () => {
    TestBed.configureTestingModule({ imports: [AccessDeniedPage], providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(AccessDeniedPage);
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.access-notice__title')?.textContent?.trim()).toBe('You cannot open this page');
    expect(element.querySelector('.access-notice__message')?.textContent).toContain('not available for your role or your school');
    expect(element.querySelector('a[href="/"]')?.textContent?.trim()).toBe('Go to my home');
  });
});
