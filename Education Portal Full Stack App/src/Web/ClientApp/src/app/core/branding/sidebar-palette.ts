import { HEX_COLOR, readableTextOn } from './contrast';

/** The CSS custom properties a school's sidebar colour sets, read by the sidebar and the login page. */
export interface SidebarPalette {
  readonly '--mm-sidebar-bg': string;
  readonly '--mm-sidebar-text': string;
  readonly '--mm-sidebar-muted': string;
  readonly '--mm-sidebar-hover-bg': string;
  readonly '--mm-sidebar-active-bg': string;
  readonly '--mm-sidebar-active-text': string;
  readonly '--mm-auth-aside-bg': string;
  readonly '--mm-auth-aside-text': string;
}

export const SIDEBAR_PALETTE_PROPERTIES: readonly (keyof SidebarPalette)[] = [
  '--mm-sidebar-bg',
  '--mm-sidebar-text',
  '--mm-sidebar-muted',
  '--mm-sidebar-hover-bg',
  '--mm-sidebar-active-bg',
  '--mm-sidebar-active-text',
  '--mm-auth-aside-bg',
  '--mm-auth-aside-text',
];

const DARK_SURFACE_RGB: readonly [number, number, number] = [0x1a, 0x25, 0x37];

function parseHexRgb(hex: string): [number, number, number] {
  return [
    parseInt(hex.slice(1, 3), 16),
    parseInt(hex.slice(3, 5), 16),
    parseInt(hex.slice(5, 7), 16),
  ];
}

function relativeLuminance(rgb: readonly [number, number, number]): number {
  const [r, g, b] = rgb.map((v) => {
    const c = v / 255;
    return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}

function toHex(rgb: readonly [number, number, number]): string {
  return '#' + rgb.map((v) => Math.max(0, Math.min(255, Math.round(v))).toString(16).padStart(2, '0')).join('');
}

/**
 * In dark mode, light school sidebar colours are darkened and desaturated toward the MaterialM dark surface (#1a2537)
 * so the sidebar never flashes as a bright light block; already-dark school colours stay intact.
 */
function adaptSidebarBackgroundForDark(hex: string): string {
  const rgb = parseHexRgb(hex);
  if (relativeLuminance(rgb) < 0.12) {
    return hex;
  }
  const weight = 0.68;
  return toHex([
    rgb[0] * (1 - weight) + DARK_SURFACE_RGB[0] * weight,
    rgb[1] * (1 - weight) + DARK_SURFACE_RGB[1] * weight,
    rgb[2] * (1 - weight) + DARK_SURFACE_RGB[2] * weight,
  ]);
}

/**
 * Builds the sidebar colours from one background colour. The text is light or dark, whichever contrasts more with the
 * background (WCAG 2.2 contrast ratio). Black or white always reaches 4.5:1 against any colour, so the theme's dark
 * text is used only when it reaches that too; any colour a school picks stays readable. Returns null for anything that is
 * not #rrggbb, so no other value can ever reach a CSS property.
 */
export function sidebarPalette(background: string, darkMode = false): SidebarPalette | null {
  if (!HEX_COLOR.test(background)) {
    return null;
  }

  const effectiveBackground = darkMode ? adaptSidebarBackgroundForDark(background) : background;
  const text = readableTextOn(effectiveBackground);
  const useDarkText = text !== '#ffffff';
  const overlay = useDarkText ? '0, 0, 0' : '255, 255, 255';

  return {
    '--mm-sidebar-bg': effectiveBackground,
    '--mm-sidebar-text': text,
    '--mm-sidebar-muted': `rgba(${useDarkText ? '17, 28, 45' : '255, 255, 255'}, 0.72)`,
    '--mm-sidebar-hover-bg': `rgba(${overlay}, 0.08)`,
    '--mm-sidebar-active-bg': `rgba(${overlay}, 0.16)`,
    '--mm-sidebar-active-text': text,
    '--mm-auth-aside-bg': effectiveBackground,
    '--mm-auth-aside-text': text,
  };
}
