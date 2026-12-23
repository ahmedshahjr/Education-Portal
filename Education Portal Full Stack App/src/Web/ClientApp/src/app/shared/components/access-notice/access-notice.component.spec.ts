import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it } from 'vitest';
import { AccessNoticeComponent } from './access-notice.component';

describe('AccessNoticeComponent (integration)', () => {
  it('shows the title and message in a Material card with a status role', () => {
    TestBed.configureTestingModule({ imports: [AccessNoticeComponent], providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(AccessNoticeComponent);
    fixture.componentRef.setInput('title', 'No access here');
    fixture.componentRef.setInput('message', 'Ask your administrator.');
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('mat-card')).not.toBeNull();
    expect(element.querySelector('[role="status"]')).not.toBeNull();
    expect(element.querySelector('.access-notice__title')?.textContent?.trim()).toBe('No access here');
    expect(element.querySelector('.access-notice__message')?.textContent?.trim()).toBe('Ask your administrator.');
  });
});
