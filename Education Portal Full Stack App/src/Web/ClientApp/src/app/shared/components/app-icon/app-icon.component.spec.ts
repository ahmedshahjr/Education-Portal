import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { AppIconComponent } from './app-icon.component';

describe('AppIconComponent', () => {
  it('applies icon-directional to directional icons for RTL mirroring', () => {
    const fixture = TestBed.createComponent(AppIconComponent);
    fixture.componentRef.setInput('name', 'chevron-right');
    fixture.detectChanges();

    const svg = fixture.nativeElement.querySelector('svg') as SVGElement;
    expect(svg.classList.contains('icon-directional')).toBe(true);
  });

  it('does not apply icon-directional to non-directional icons or when noFlip is true', () => {
    const fixture = TestBed.createComponent(AppIconComponent);
    fixture.componentRef.setInput('name', 'home');
    fixture.detectChanges();
    expect((fixture.nativeElement.querySelector('svg') as SVGElement).classList.contains('icon-directional')).toBe(false);

    fixture.componentRef.setInput('name', 'chevron-right');
    fixture.componentRef.setInput('noFlip', true);
    fixture.detectChanges();
    expect((fixture.nativeElement.querySelector('svg') as SVGElement).classList.contains('icon-directional')).toBe(false);
  });
});
