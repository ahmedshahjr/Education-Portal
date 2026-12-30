import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatTabsModule } from '@angular/material/tabs';
import { ActivatedRoute } from '@angular/router';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { AssessmentsPanelComponent } from './assessments-panel.component';
import { GradingScalesPanelComponent } from './grading-scales-panel.component';
import { ReportCardPanelComponent } from './report-card-panel.component';

/** Exams (Exams module): the grading scales, the assessments of each course with their scores, and report cards. */
@Component({
  selector: 'app-exams-page',
  imports: [MatTabsModule, PageHeaderComponent, GradingScalesPanelComponent, AssessmentsPanelComponent, ReportCardPanelComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './exams.page.html',
  styleUrl: '../academics/academics.css',
})
export class ExamsPage {
  /** The first tab, or the grading scales when the way back from adding one asks for them (`?tab=scales`). */
  protected readonly firstTab = inject(ActivatedRoute).snapshot.queryParamMap.get('tab') === 'scales' ? 1 : 0;
}
