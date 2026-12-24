import { TestBed } from '@angular/core/testing';
import { MatDialogRef } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { APP_NAV_SECTIONS } from '../../../core/layout/navigation';
import { configureSignedIn } from '../../../testing/signed-in';
import { QuickSearchDialogComponent } from './quick-search-dialog.component';

const routeOf = (id: string) => APP_NAV_SECTIONS.flatMap((s) => s.items).find((i) => i.id === id)!.route;

/** Signs in through the real services and renders the dialog; only the dialog reference is faked. */
async function renderDialog(options: Parameters<typeof configureSignedIn>[0]) {
  const close = vi.fn();
  await configureSignedIn({ ...options, providers: [{ provide: MatDialogRef, useValue: { close } }] });
  const router = TestBed.inject(Router);
  const navigate = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
  const fixture = TestBed.createComponent(QuickSearchDialogComponent);
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  const input = element.querySelector<HTMLInputElement>('input')!;
  const type = (value: string) => {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  };
  const press = (key: string) => {
    input.dispatchEvent(new KeyboardEvent('keydown', { key }));
    fixture.detectChanges();
  };
  const rows = () => [...element.querySelectorAll<HTMLElement>('[role="option"]')];
  return { element, input, type, press, rows, close, navigate };
}

describe('QuickSearchDialogComponent with the real menu (integration)', () => {
  it('lists the first screens the user may open before anything is typed', async () => {
    const { rows } = await renderDialog({ administrator: false, master: false, modules: [] });
    expect(rows().map((r) => r.textContent?.trim())).toEqual([expect.stringContaining('Dashboard')]);
  });

  it('filters to the visible screens only, matching the menu section as well as the label', async () => {
    const { type, rows } = await renderDialog({ administrator: true, master: false, modules: ['School', 'Campus'], rights: [{ module: 'Campus', rights: [{ right: 'View' }] }] });

    type('campus');
    expect(rows().map((r) => r.textContent)).toEqual(expect.arrayContaining([expect.stringContaining('Campuses')]));

    type('master portal');
    expect(rows().length).toBe(0);
    type('schools');
    expect(rows().length).toBe(0);
  });

  it('shows a message when nothing matches', async () => {
    const { type, element } = await renderDialog({ administrator: false, master: false, modules: [] });
    type('zzz-no-such-screen');
    expect(element.querySelector('[role="status"]')?.textContent).toContain('No screens match your search.');
  });

  it('moves the highlight with the arrow keys and opens the highlighted screen on Enter', async () => {
    const { press, navigate, close, rows } = await renderDialog({ administrator: true, master: false, modules: ['School', 'Campus'], rights: [{ module: 'Campus', rights: [{ right: 'View' }] }] });
    const highlighted = () => rows().findIndex((r) => r.getAttribute('aria-selected') === 'true');
    expect(highlighted()).toBe(0);

    press('ArrowDown');
    expect(highlighted()).toBe(1);
    press('ArrowUp');
    press('ArrowUp');
    expect(highlighted()).toBe(0);

    press('ArrowDown');
    press('Enter');
    expect(close).toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith(routeOf('subscription'));
  });

  it('opens nothing on Enter when the list is empty', async () => {
    const { type, press, navigate, close } = await renderDialog({ administrator: false, master: false, modules: [] });
    type('zzz-no-such-screen');
    press('Enter');
    expect(navigate).not.toHaveBeenCalled();
    expect(close).not.toHaveBeenCalled();
  });
});
