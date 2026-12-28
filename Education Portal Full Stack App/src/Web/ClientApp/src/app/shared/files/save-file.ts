import type { Observable } from 'rxjs';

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

/** Requests a file from the API and saves it when it arrives; a failed request goes to onError (EDP-64, EDP-65 report cards). */
export function saveDownload(document: Document, request: Observable<{ data: Blob }>, fileName: string, onError: (error: unknown) => void): void {
  request.subscribe({
    next: (file) => saveFile(document, file.data, fileName),
    error: onError,
  });
}
