import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { ChildHomeworkDto, HomeworkCompletion, HomeworkFileInfoDto } from '../../web-api-client';

/** The selected child's homework with the teacher's verdicts (EDP-61, EDP-64). */
@Component({
  selector: 'app-child-homework',
  imports: [LocalDatePipe, MatButtonModule, EmptyStateComponent, LoadingStateComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './child-homework.component.html',
  styleUrl: './my-children.page.css',
})
export class ChildHomeworkComponent {
  /** Null while it loads. */
  readonly records = input.required<readonly ChildHomeworkDto[] | null>();
  readonly error = input.required<string | null>();
  readonly download = output<ChildHomeworkDto>();
  readonly downloadWorksheet = output<{ readonly item: ChildHomeworkDto; readonly sheet: HomeworkFileInfoDto }>();

  /** The teacher's verdict on the child's work (EDP-61), or "Not marked yet" until the teacher records one. */
  protected homeworkVerdictLabel(item: ChildHomeworkDto): string {
    const verdict = item.completion as unknown as HomeworkCompletion | undefined;
    if (verdict === HomeworkCompletion.Completed) return $localize`:@@homework.completionCompleted:Completed`;
    if (verdict === HomeworkCompletion.Incomplete) return $localize`:@@homework.completionIncomplete:Incomplete`;
    if (verdict === HomeworkCompletion.Missing) return $localize`:@@homework.completionMissing:Missing`;
    return $localize`:@@myChildren.homeworkNotMarked:Not marked yet`;
  }
}
