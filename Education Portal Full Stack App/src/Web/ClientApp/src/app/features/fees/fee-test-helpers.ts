/** Finds the button with this exact text in a rendered fee screen, for the specs. */
export function buttonByText(element: HTMLElement, label: string): HTMLButtonElement | undefined {
  return Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.trim() === label) as HTMLButtonElement | undefined;
}
