/** WCAG 2.2 contrast helpers for colours a school picks. */
export const HEX_COLOR = /^#[0-9a-f]{6}$/i;

const DARK_TEXT = '#111c2d';
const BLACK_TEXT = '#000000';
const LIGHT_TEXT = '#ffffff';
const MIN_CONTRAST = 4.5;

/**
 * The text colour to draw on a #rrggbb background: light or dark, whichever contrasts more. Black or white always
 * reaches 4.5:1 against any colour, so the theme's dark text is used only when it reaches that too.
 */
export function readableTextOn(background: string): string {
  if (contrastRatio(background, BLACK_TEXT) <= contrastRatio(background, LIGHT_TEXT)) {
    return LIGHT_TEXT;
  }
  return contrastRatio(background, DARK_TEXT) >= MIN_CONTRAST ? DARK_TEXT : BLACK_TEXT;
}

export function contrastRatio(first: string, second: string): number {
  const [lighter, darker] = [relativeLuminance(first), relativeLuminance(second)].sort((a, b) => b - a);
  return (lighter + 0.05) / (darker + 0.05);
}

function relativeLuminance(hex: string): number {
  const channels = [1, 3, 5].map((start) => parseInt(hex.slice(start, start + 2), 16) / 255);
  const [r, g, b] = channels.map((c) => (c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4));
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}
