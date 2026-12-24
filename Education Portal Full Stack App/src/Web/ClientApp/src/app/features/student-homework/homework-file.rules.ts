/**
 * The limits of a student's homework file (EDP-61). They mirror HomeworkFileRules on the server, so a wrong file is refused before
 * any request is sent. The server still checks every file again.
 */
export const HOMEWORK_FILE_MAX_BYTES = 10 * 1024 * 1024;

/** The most files a student may hand in for one homework (EDP-61). Mirrors HomeworkFileRules.MaxFiles. */
export const HOMEWORK_FILE_MAX_COUNT = 3;

/** The Word content type of a .docx file (mirrors HomeworkFileRules.WordContentType). */
export const HOMEWORK_WORD_CONTENT_TYPE = 'application/vnd.openxmlformats-officedocument.wordprocessingml.document';

/** The file picker's accept list: PDF, Word (.docx), PNG, JPEG or WebP. */
export const HOMEWORK_FILE_ACCEPT = `application/pdf,${HOMEWORK_WORD_CONTENT_TYPE},image/png,image/jpeg,image/webp`;

export type HomeworkFileProblem = 'too-large' | 'not-allowed';

const PDF_SIGNATURE = [0x25, 0x50, 0x44, 0x46, 0x2d];
const PNG_SIGNATURE = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];
const JPEG_SIGNATURE = [0xff, 0xd8, 0xff];
const RIFF_SIGNATURE = [0x52, 0x49, 0x46, 0x46];
const WEBP_SIGNATURE = [0x57, 0x45, 0x42, 0x50];
const ZIP_SIGNATURE = [0x50, 0x4b, 0x03, 0x04];
const WORD_ENTRY = 'word/document.xml';

/** The content type of the first bytes of a file, or null when the bytes are not PDF, PNG, JPEG or WebP. */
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
  if (startsWith(head, RIFF_SIGNATURE) && head.length >= 12 && startsWith(head.subarray(8), WEBP_SIGNATURE)) {
    return 'image/webp';
  }
  return null;
}

/** Checks a chosen file: its size first, then its first bytes, and for a zip archive whether it holds a Word document. Null means the file may be sent. */
export async function homeworkFileProblem(file: File): Promise<HomeworkFileProblem | null> {
  if (file.size > HOMEWORK_FILE_MAX_BYTES) {
    return 'too-large';
  }
  const head = new Uint8Array(await file.slice(0, 12).arrayBuffer());
  if (startsWith(head, ZIP_SIGNATURE)) {
    const bytes = new Uint8Array(await file.arrayBuffer());
    return containsBytes(bytes, new TextEncoder().encode(WORD_ENTRY)) ? null : 'not-allowed';
  }
  return detectHomeworkFileType(head) === null ? 'not-allowed' : null;
}

/** True when the sequence of bytes appears anywhere in the file. A zip stores each entry name in plain bytes. */
function containsBytes(haystack: Uint8Array, needle: Uint8Array): boolean {
  for (let start = 0; start + needle.length <= haystack.length; start++) {
    if (needle.every((byte, index) => haystack[start + index] === byte)) {
      return true;
    }
  }
  return false;
}

function startsWith(bytes: Uint8Array, signature: readonly number[]): boolean {
  return bytes.length >= signature.length && signature.every((byte, index) => bytes[index] === byte);
}
