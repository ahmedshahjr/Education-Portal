import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { SearchInputComponent } from './search-input.component';

@Component({
  imports: [SearchInputComponent],
  template: `<app-search-input [(value)]="query" ariaLabel="Find students" />`,
})
class HostComponent {
  readonly query = signal('');
}

function setUp() {
  const fixture = TestBed.createComponent(HostComponent);
  fixture.detectChanges();
  const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;
  return { fixture, host: fixture.componentInstance, input };
}

describe('SearchInputComponent', () => {
  it('renders a 40px search field labelled for the screen reader', () => {
    const { input } = setUp();

    expect(input.type).toBe('search');
    expect(input.getAttribute('aria-label')).toBe('Find students');
    expect(input.classList).toContain('mm-search__input');
    expect(input.placeholder).toBe('Search...');
  });

  it('hides the clear button until something is typed', () => {
    const { fixture } = setUp();

    expect(fixture.nativeElement.querySelector('.mm-search__clear')).toBeNull();
  });

  it('writes what is typed into the bound value', () => {
    const { fixture, host, input } = setUp();

    input.value = 'Aisha';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    expect(host.query()).toBe('Aisha');
    expect(fixture.nativeElement.querySelector('.mm-search__clear')).not.toBeNull();
  });

  it('clears the value when the clear button is pressed', () => {
    const { fixture, host, input } = setUp();
    input.value = 'Aisha';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    (fixture.nativeElement.querySelector('.mm-search__clear') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(host.query()).toBe('');
    expect(input.value).toBe('');
    expect(fixture.nativeElement.querySelector('.mm-search__clear')).toBeNull();
  });
});
