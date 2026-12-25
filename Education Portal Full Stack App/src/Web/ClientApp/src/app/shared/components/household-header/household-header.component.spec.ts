import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HouseholdHeaderComponent } from './household-header.component';

@Component({
  imports: [HouseholdHeaderComponent],
  template: `<app-household-header
    [firstName]="first()"
    [lastName]="last()"
    [classLabel]="level()"
    [campusName]="campus()"
  />`,
})
class HostComponent {
  readonly first = signal('Ali');
  readonly last = signal<string | null>('Khan');
  readonly level = signal<string | null>('Class 1');
  readonly campus = signal<string | null>('Main');
}

describe('HouseholdHeaderComponent', () => {
  function render(): HTMLElement {
    const fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows the name, class and campus of the selected child', () => {
    const element = render();
    const header = element.querySelector('[aria-label="Household"]');

    expect(header?.textContent).toContain('Ali Khan');
    expect(header?.textContent).toContain('Class 1');
    expect(header?.textContent).toContain('Campus Main');
  });

  it('hides the class and campus when the server sends none', () => {
    const fixture = TestBed.createComponent(HostComponent);
    fixture.componentInstance.last.set(null);
    fixture.componentInstance.level.set(null);
    fixture.componentInstance.campus.set(null);
    fixture.detectChanges();

    const header = (fixture.nativeElement as HTMLElement).querySelector('[aria-label="Household"]');
    expect(header?.textContent?.trim()).toBe('Ali');
  });
});
