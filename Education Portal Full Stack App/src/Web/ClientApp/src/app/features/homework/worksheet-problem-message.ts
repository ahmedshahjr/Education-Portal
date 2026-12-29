import { HomeworkFileProblem } from '../student-homework/homework-file.rules';

/** The message for a worksheet the browser refused before sending it (EDP-64). */
export function worksheetProblemMessage(problem: HomeworkFileProblem): string {
  return problem === 'too-large'
    ? $localize`:@@homework.worksheetTooLarge:The file is larger than 10 MB.`
    : $localize`:@@homework.worksheetType:Attach a PDF, PNG, JPEG or WebP file.`;
}
