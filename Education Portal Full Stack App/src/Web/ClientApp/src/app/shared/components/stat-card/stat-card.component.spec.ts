import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it } from 'vitest';
import { StatusBadgeComponent } from '../status-badge/status-badge.component';
import { StatCardComponent } from './stat-card.component';

describe('StatCardComponent & StatusBadgeComponent (UI-2.5)', () => {
  it('renders stat card label, value, tone class, and loading skeleton', () => {
    TestBed.configureTestingModule({
      imports: [StatCardComponent],
      providers: [provideRouter([])],
    });
    const fixture = TestBed.createComponent(StatCardComponent);
    fixture.componentRef.setInput('label', 'Active students');
    fixture.componentRef.setInput('value', 420);
    fixture.componentRef.setInput('tone', 'success');
    fixture.detectChanges();

    const card = fixture.nativeElement.querySelector('.mm-stat-card') as HTMLElement;
    expect(card.classList.contains('mm-stat-card--success')).toBe(true);
    expect(card.textContent).toContain('Active students');
    expect(card.textContent).toContain('420');

    fixture.componentRef.setInput('loading', true);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.mm-stat-card__skeleton')).not.toBeNull();
  });

  it('renders status badge with extended semantic tones', () => {
    const fixture = TestBed.createComponent(StatusBadgeComponent);
    fixture.componentRef.setInput('tone', 'info');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.mm-badge--soft-info')).not.toBeNull();

    fixture.componentRef.setInput('tone', 'neutral');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.mm-badge--soft-neutral')).not.toBeNull();
  });
});
