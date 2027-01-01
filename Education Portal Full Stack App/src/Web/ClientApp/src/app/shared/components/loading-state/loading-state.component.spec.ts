import { TestBed } from '@angular/core/testing';
import { EmptyStateComponent } from '../empty-state/empty-state.component';
import { LoadingStateComponent } from './loading-state.component';

describe('LoadingStateComponent & EmptyStateComponent (UI-2.6)', () => {
  it('renders table, card, and form skeleton variants', () => {
    const fixture = TestBed.createComponent(LoadingStateComponent);
    fixture.componentRef.setInput('rows', 3);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('.mm-loading__bar').length).toBe(3);

    fixture.componentRef.setInput('variant', 'card');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('.mm-loading__card').length).toBe(3);

    fixture.componentRef.setInput('variant', 'form');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('.mm-loading__field').length).toBe(3);
  });

  it('renders error tone with role=alert and emits retry action', () => {
    const fixture = TestBed.createComponent(EmptyStateComponent);
    let retried = false;
    fixture.componentRef.setInput('tone', 'error');
    fixture.componentRef.setInput('icon', 'alert-triangle');
    fixture.componentRef.setInput('title', 'Network error');
    fixture.componentRef.setInput('actionLabel', 'Retry');
    fixture.componentInstance.action.subscribe(() => {
      retried = true;
    });
    fixture.detectChanges();

    const container = fixture.nativeElement.querySelector('.mm-empty') as HTMLElement;
    expect(container.getAttribute('role')).toBe('alert');
    expect(fixture.nativeElement.querySelector('.mm-icon-pill--soft-error')).not.toBeNull();

    const btn = fixture.nativeElement.querySelector('button') as HTMLButtonElement;
    btn.click();
    expect(retried).toBe(true);
  });
});
