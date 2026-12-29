import { ChangeDetectionStrategy, Component, inject, input, OnInit, signal } from '@angular/core';
import { problemMessages } from '../../core/http/problem-details';
import { AssignmentDto, AssignmentsClient, HomeworkFileInfoDto } from '../../web-api-client';
import { HOMEWORK_FILE_ACCEPT, HOMEWORK_FILE_MAX_COUNT, homeworkFileProblem } from '../student-homework/homework-file.rules';
import { WorksheetApi } from './worksheet.api';
import { worksheetProblemMessage } from './worksheet-problem-message';

/** The worksheets students get with one homework (EDP-64). */
@Component({
  selector: 'app-homework-worksheets',
  imports: [],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homework-worksheets.component.html',
  styleUrls: ['../academics/academics.css', './homework-assignments.page.css'],
})
export class HomeworkWorksheetsComponent implements OnInit {
  private readonly assignments = inject(AssignmentsClient);
  private readonly worksheetFiles = inject(WorksheetApi);

  readonly assignment = input.required<AssignmentDto>();

  /** The worksheets attached to the homework, and the state of the attach control (EDP-64). */
  protected readonly worksheets = signal<readonly HomeworkFileInfoDto[]>([]);
  protected readonly worksheetError = signal<string | null>(null);
  protected readonly attachingWorksheet = signal(false);
  protected readonly worksheetAccept = HOMEWORK_FILE_ACCEPT;
  protected readonly maxWorksheets = HOMEWORK_FILE_MAX_COUNT;

  ngOnInit(): void {
    this.loadWorksheets();
  }

  /** Lists the worksheets the homework already has, for the grading panel. */
  private loadWorksheets(): void {
    this.worksheetError.set(null);
    this.assignments.getWorksheets(this.assignment().id).subscribe({
      next: (list) => this.worksheets.set(list),
      error: (error: unknown) => this.worksheetError.set(problemMessages(error)[0]),
    });
  }

  /** Checks the chosen worksheet, then attaches it to the homework (EDP-64). A wrong file is refused before any request. */
  protected async chooseWorksheet(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }

    this.worksheetError.set(null);
    if (this.worksheets().length >= HOMEWORK_FILE_MAX_COUNT) {
      this.worksheetError.set($localize`:@@homework.worksheetLimit:A homework takes at most three worksheets.`);
      return;
    }
    const problem = await homeworkFileProblem(file);
    if (problem) {
      this.worksheetError.set(worksheetProblemMessage(problem));
      return;
    }

    this.attachingWorksheet.set(true);
    this.worksheetFiles.upload(this.assignment().id, file).subscribe({
      next: () => {
        this.attachingWorksheet.set(false);
        this.loadWorksheets();
      },
      error: (error: unknown) => {
        this.attachingWorksheet.set(false);
        this.worksheetError.set(problemMessages(error)[0]);
      },
    });
  }
}
