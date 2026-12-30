/** The client mirror of the server's attachment rules (EDP-90). The server checks the file's content again. */
export const MAX_ATTACHMENTS = 5;
export const MAX_ATTACHMENT_BYTES = 10 * 1024 * 1024;
const ALLOWED_TYPES = ['application/pdf', 'image/png', 'image/jpeg', 'image/webp'];

/** The message for a file that would be refused, or null when it may be sent. */
export function attachmentProblem(file: File, attached: number): string | null {
  if (attached >= MAX_ATTACHMENTS) {
    return $localize`:@@vouchers.attachments.limit:A voucher can have at most 5 attachments.`;
  }
  if (!ALLOWED_TYPES.includes(file.type)) {
    return $localize`:@@vouchers.attachments.type:An attachment must be a PDF, PNG, JPEG or WebP file.`;
  }
  if (file.size > MAX_ATTACHMENT_BYTES) {
    return $localize`:@@vouchers.attachments.size:An attachment can be at most 10 MB.`;
  }
  return null;
}
