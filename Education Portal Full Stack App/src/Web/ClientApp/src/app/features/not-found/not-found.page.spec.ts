import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it } from 'vitest';
import { NotFoundPage } from './not-found.page';

describe('NotFoundPage (integration)', () => {
  it('tells the user the address does not match a page, with a way back home', () => {
    TestBed.configureTestingModule({ imports: [NotFoundPage], providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(NotFoundPage);
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.access-notice__title')?.textContent?.trim()).toBe('Page not found');
    expect(element.querySelector('.access-notice__message')?.textContent).toContain('does not match a page in the portal');
    expect(element.querySelector('a[href="/"]')?.textContent?.trim()).toBe('Go to my home');
  });
});
