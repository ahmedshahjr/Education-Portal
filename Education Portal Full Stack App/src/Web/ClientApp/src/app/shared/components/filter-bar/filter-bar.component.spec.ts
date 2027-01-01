import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { FilterBarComponent, FilterChip } from './filter-bar.component';

@Component({
  imports: [FilterBarComponent],
  template: `
    <app-filter-bar
      [activeChips]="chips()"
      [hasAdvanced]="true"
      (chipRemove)="removed.set($event)"
      (clearAll)="cleared.set(true)"
      (applyAdvanced)="applied.set(true)"
    >
      <div filter-advanced class="test-adv">Campus filter</div>
    </app-filter-bar>
  `,
})
class HostComponent {
  readonly chips = signal<readonly FilterChip[]>([{ key: 'campus', label: 'Campus', value: 'Main' }]);
  readonly removed = signal<string | null>(null);
  readonly cleared = signal(false);
  readonly applied = signal(false);
}

describe('FilterBarComponent', () => {
  it('renders active filter chips, emits chipRemove, and clears all filters', () => {
    const fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelectorAll('.mm-filter-chip').length).toBe(1);
    expect(el.querySelector('.mm-filter-bar__badge')?.textContent?.trim()).toBe('1');

    el.querySelector<HTMLButtonElement>('.mm-filter-chip__remove')!.click();
    expect(fixture.componentInstance.removed()).toBe('campus');

    el.querySelector<HTMLButtonElement>('.mm-filter-bar__clear')!.click();
    expect(fixture.componentInstance.cleared()).toBe(true);
  });

  it('opens the advanced filter drawer/sheet and closes on Apply', () => {
    const fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelector('.mm-filter-panel')).toBeNull();
    el.querySelector<HTMLButtonElement>('.mm-filter-bar__trigger')!.click();
    fixture.detectChanges();

    expect(el.querySelector('.mm-filter-panel')).not.toBeNull();
    expect(el.querySelector('.test-adv')?.textContent).toContain('Campus filter');

    const applyBtn = el.querySelector<HTMLButtonElement>('.mm-filter-panel__foot button[mat-flat-button]')!;
    applyBtn.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.applied()).toBe(true);
    expect(el.querySelector('.mm-filter-panel')).toBeNull();
  });
});
