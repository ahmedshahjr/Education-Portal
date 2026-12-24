import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { APP_NAV_SECTIONS } from '../../../core/layout/navigation';
import { configureSignedIn } from '../../../testing/signed-in';
import { TopbarComponent } from './topbar.component';

/** The route of a menu item, read from the menu definition the app uses. */
const routeOf = (id: string) => APP_NAV_SECTIONS.flatMap((s) => s.items).find((i) => i.id === id)!.route;

/** Signs in through the real services, then renders the real top bar. */
async function renderTopbar(options: Parameters<typeof configureSignedIn>[0]) {
  await configureSignedIn(options);
  const fixture = TestBed.createComponent(TopbarComponent);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  const button = (label: string) => element.querySelector<HTMLButtonElement>(`button[aria-label="${label}"]`);
  const openMenu = async (trigger: HTMLButtonElement) => {
    trigger.click();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  };
  return { element, button, openMenu };
}

/** The menu panels are attached to the document body, outside the component, so they are read from the overlay. */
const overlayLinks = (): string[] =>
  [...document.querySelectorAll<HTMLAnchorElement>('.cdk-overlay-container a[href]')].map((a) => a.getAttribute('href') ?? '');

describe('TopbarComponent with the real sign-in, modules and rights (integration)', () => {
  it('offers in the shortcuts grid only the screens the school administrator may open', async () => {
    const { button, openMenu } = await renderTopbar({ administrator: true, master: false, modules: ['School', 'Campus'], rights: [{ module: 'Campus', rights: [{ right: 'View' }] }] });
    await openMenu(button('Quick shortcuts')!);

    const links = overlayLinks();
    expect(links).toContain(routeOf('subscription'));
    expect(links).toContain(routeOf('campuses'));
    expect(links).not.toContain(routeOf('schools'));
    expect(links).not.toContain(routeOf('people'));
  });

  it('hides the shortcuts button when the user has one screen or fewer to open', async () => {
    const { button } = await renderTopbar({ administrator: false, master: false, modules: [] });
    expect(button('Quick shortcuts')).toBeNull();
  });

  it('offers Change password in the account menu to any signed-in user', async () => {
    const { button, openMenu } = await renderTopbar({ administrator: false, master: false, modules: [] });
    await openMenu(button('Account menu')!);

    expect(overlayLinks()).toContain('/change-password');
  });

  it('opens the quick-jump search from the search button', async () => {
    const { button } = await renderTopbar({ administrator: false, master: false, modules: [] });
    button('Search screens')!.click();

    expect(document.querySelector('app-quick-search-dialog input')).not.toBeNull();
  });
});
