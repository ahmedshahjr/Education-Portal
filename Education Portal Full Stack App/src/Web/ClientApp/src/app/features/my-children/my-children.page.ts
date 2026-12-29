import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTabsModule } from '@angular/material/tabs';
import { catchError, forkJoin, of } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { HouseholdHeaderComponent } from '../../shared/components/household-header/household-header.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ClassLevel, MyNoticeDto, ParentsClient, UserDetailsDto } from '../../web-api-client';
import { classLevelLabel } from '../school-page/school-page.labels';
import { ChildAttendanceComponent } from './child-attendance.component';
import { ChildDownloads } from './child-downloads';
import { ChildFeesState } from './child-fees-state';
import { ChildFeesComponent } from './child-fees.component';
import { ChildHomeworkComponent } from './child-homework.component';
import { ChildHostelComponent } from './child-hostel.component';
import { ChildLeaveState } from './child-leave-state';
import { ChildLeaveComponent } from './child-leave.component';
import { ChildRecords } from './child-records';
import { ChildResultsComponent } from './child-results.component';
import { ChildSelection } from './child-selection';
import { ChildTimetableComponent } from './child-timetable.component';
import { ChildTransportComponent } from './child-transport.component';
import { ParentNoticesComponent } from './parent-notices.component';

/**
 * A parent's own portal (EDP-65): a child switcher, then the selected child's attendance and homework. Every child is read
 * from the server, which refuses a child not linked to the parent, so this page only chooses which linked child to show.
 */
@Component({
  selector: 'app-my-children-page',
  imports: [
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    MatTabsModule,
    PageHeaderComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    HouseholdHeaderComponent,
    ChildAttendanceComponent,
    ChildResultsComponent,
    ChildHostelComponent,
    ChildTransportComponent,
    ChildTimetableComponent,
    ChildHomeworkComponent,
    ChildFeesComponent,
    ChildLeaveComponent,
    ParentNoticesComponent,
  ],
  providers: [ChildSelection, ChildRecords, ChildFeesState, ChildLeaveState, ChildDownloads],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-children.page.html',
  styleUrl: './my-children.page.css',
})
export class MyChildrenPage {
  private readonly parents = inject(ParentsClient);
  private readonly fees = inject(ChildFeesState);
  private readonly leave = inject(ChildLeaveState);
  protected readonly selection = inject(ChildSelection);
  protected readonly records = inject(ChildRecords);
  protected readonly downloads = inject(ChildDownloads);

  protected readonly loadError = signal<string | null>(null);
  /** School notices sent to the signed-in parent (EDP-65). They are not per child, so they load once with the page. */
  protected readonly notices = signal<readonly MyNoticeDto[] | null>(null);
  protected readonly noticesError = signal<string | null>(null);

  /** The household header's class level. The API sends the enum name (for example Class1) for a nullable enum, which the generated client types as a class, so it is read as the enum here. */
  protected levelLabel(level: unknown): string {
    return classLevelLabel(level as ClassLevel);
  }
  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    if (this.selection.communicationEnabled()) {
      this.loadNotices();
    }
    // The summaries carry each child's notice flags, so the first child is selected only once both have answered.
    forkJoin({
      summaries: this.parents.getMyChildSummaries().pipe(catchError(() => of([]))),
      children: this.parents.getMyChildren(),
    }).subscribe({
      next: ({ summaries, children }) => {
        this.selection.summaries.set(summaries);
        this.selection.children.set(children);
        if (children.length > 0 && this.selection.selectedId() === null) {
          this.select(children[0].id);
        }
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Shows one child. Anything still loading for the previous child is cleared, and a late reply for it is ignored. */
  protected select(childId: string): void {
    this.selection.selectedId.set(childId);
    this.fees.reset();
    this.leave.reset();
    this.records.load(childId);
  }

  private loadNotices(): void {
    this.noticesError.set(null);
    this.parents.getMyNotices().subscribe({
      next: (rows) => this.notices.set(rows),
      error: (error: unknown) => this.noticesError.set(problemMessages(error)[0]),
    });
  }

  protected fullName(child: UserDetailsDto): string {
    return `${child.firstName}${child.middleName ? ' ' + child.middleName : ''} ${child.lastName}`;
  }
}
