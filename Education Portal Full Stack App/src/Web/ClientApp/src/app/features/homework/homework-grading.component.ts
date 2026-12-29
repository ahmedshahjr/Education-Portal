import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { AssignmentDto } from '../../web-api-client';
import { HomeworkRosterComponent } from './homework-roster.component';
import { HomeworkWorksheetsComponent } from './homework-worksheets.component';

/** One homework opened for grading: its instructions, worksheets and class roster. */
@Component({
  selector: 'app-homework-grading',
  imports: [MatCardModule, HomeworkWorksheetsComponent, HomeworkRosterComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homework-grading.component.html',
  styleUrls: ['../academics/academics.css', './homework-assignments.page.css'],
})
export class HomeworkGradingComponent {
  readonly assignment = input.required<AssignmentDto>();
}
