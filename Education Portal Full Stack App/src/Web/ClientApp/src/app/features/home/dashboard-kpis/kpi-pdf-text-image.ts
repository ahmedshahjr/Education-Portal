/** A line of text drawn as a picture, sized in millimetres for the PDF. */
export interface TextPicture {
  readonly data: string;
  readonly widthMm: number;
  readonly heightMm: number;
  /** From the top of the picture to the text's baseline. */
  readonly ascentMm: number;
}

export type TextImage = (text: string, sizePt: number, bold: boolean, maxWidthMm: number) => TextPicture | null;

const MM_PER_PT = 25.4 / 72;
/** Canvas pixels per millimetre: about 300 dots per inch, sharp enough to print. */
const PX_PER_MM = 12;

/** True when the text has a character the built-in PDF fonts cannot write (anything outside Latin-1 and its punctuation). */
export function needsTextImage(text: string): boolean {
  return /[^\u0000-\u00ff\u2013\u2014\u2018\u2019\u201c\u201d\u2022\u2026\u20ac]/.test(text);
}

/**
 * Draws one line on a canvas with the browser's own fonts, so Arabic and Urdu letters are joined and ordered correctly. A line
 * wider than `maxWidthMm` is squeezed to fit. Returns null where there is no canvas, and the caller writes plain text.
 */
export const drawTextImage: TextImage = (text, sizePt, bold, maxWidthMm) => {
  const canvas = document.createElement('canvas');
  const context = canvas.getContext('2d');
  if (!context) {
    return null;
  }
  const sizePx = sizePt * MM_PER_PT * PX_PER_MM;
  const font = `${bold ? 'bold ' : ''}${sizePx}px sans-serif`;
  context.font = font;
  const widthPx = Math.ceil(Math.min(context.measureText(text).width, maxWidthMm * PX_PER_MM));
  const ascentPx = Math.ceil(sizePx * 1.1);
  canvas.width = Math.max(widthPx, 1);
  canvas.height = ascentPx + Math.ceil(sizePx * 0.6);

  // Resizing a canvas clears its settings.
  context.font = font;
  context.direction = 'rtl';
  context.textAlign = 'right';
  context.fillText(text, canvas.width, ascentPx, canvas.width);

  return {
    data: canvas.toDataURL('image/png'),
    widthMm: canvas.width / PX_PER_MM,
    heightMm: canvas.height / PX_PER_MM,
    ascentMm: ascentPx / PX_PER_MM,
  };
};
