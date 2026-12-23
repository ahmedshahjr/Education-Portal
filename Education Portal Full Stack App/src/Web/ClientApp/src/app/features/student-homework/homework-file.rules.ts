/**
 * The limits of a student's homework file (EDP-61). They mirror HomeworkFileRules on the server, so a wrong file is refused before
 * any request is sent. The server still checks every file again.
 */
export const HOMEWORK_FILE_MAX_BYTES = 5 * 1024 * 1024;

/** The file picker's accept list: PDF, PNG or JPEG. */
export const HOMEWORK_FILE_ACCEPT = 'application/pdf,image/png,image/jpeg';

export type HomeworkFileProblem = 'too-large' | 'not-allowed';

const PDF_SIGNATURE = [0x25, 0x50, 0x44, 0x46, 0x2d];
const PNG_SIGNATURE = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];
const JPEG_SIGNATURE = [0xff, 0xd8, 0xff];

/** The content type of the first bytes of a file, or null when the bytes are not PDF, PNG or JPEG. */
export function detectHomeworkFileType(head: Uint8Array): string | null {
  if (startsWith(head, PDF_SIGNATURE)) {
    return 'application/pdf';
  }
  if (startsWith(head, PNG_SIGNATURE)) {
    return 'image/png';
  }
  if (startsWith(head, JPEG_SIGNATURE)) {
    return 'image/jpeg';
  }
  return null;
}

/** Checks a chosen file: its size first, then its first bytes. Null means the file may be sent. */
export async function homeworkFileProblem(file: File): Promise<HomeworkFileProblem | null> {
  if (file.size > HOMEWORK_FILE_MAX_BYTES) {
    return 'too-large';
  }
  const head = new Uint8Array(await file.slice(0, PNG_SIGNATURE.length).arrayBuffer());
  return detectHomeworkFileType(head) === null ? 'not-allowed' : null;
}

function startsWith(bytes: Uint8Array, signature: readonly number[]): boolean {
  return bytes.length >= signature.length && signature.every((byte, index) => bytes[index] === byte);
}
