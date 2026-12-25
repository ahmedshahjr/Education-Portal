import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { DayLessonsComponent } from '../my-teaching-day/day-lessons.component';
import { StudentDashboardComponent } from './student-dashboard.component';
import { MyStudentDayApi } from './my-student-day.api';

/** The student's own day (EDP-64): the lessons of the classes the student is enrolled in, read only. */
@Component({
  selector: 'app-my-student-day-page',
  imports: [MatCardModule, PageHeaderComponent, DayLessonsComponent, StudentDashboardComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-student-day.page.html',
})
export class MyStudentDayPage {
  private readonly api = inject(MyStudentDayApi);

  protected readonly loadLessons = () => this.api.listLessons(null);
}
