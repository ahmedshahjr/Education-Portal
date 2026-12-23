/**
 * Saves a file the API returned, through a temporary object URL, so the browser shows its usual download. The URL is
 * released straight after the click.
 */
export function saveFile(document: Document, data: Blob, fileName: string): void {
  const url = URL.createObjectURL(data);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.click();
  URL.revokeObjectURL(url);
}
