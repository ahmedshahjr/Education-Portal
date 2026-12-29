import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { gradeText, overallResult, percentageText, subjectMarks } from '../../shared/exams/exam-result-labels';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { MyTermResultDto } from '../../web-api-client';

/** The selected child's published report cards (EDP-65). */
@Component({
  selector: 'app-child-results',
  imports: [MatButtonModule, EmptyStateComponent, LoadingStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './child-results.component.html',
  styleUrl: './my-children.page.css',
})
export class ChildResultsComponent {
  /** Null while it loads. */
  readonly records = input.required<readonly MyTermResultDto[] | null>();
  readonly error = input.required<string | null>();
  readonly download = output<MyTermResultDto>();

  protected readonly subjectMarks = subjectMarks;
  protected readonly overallResult = overallResult;
  protected readonly percentageText = percentageText;
  protected readonly gradeText = gradeText;
}
