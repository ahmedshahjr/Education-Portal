import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatTabsModule } from '@angular/material/tabs';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { MyCourseAttendanceDto, MyHomeworkDto, ParentsClient, UserDetailsDto } from '../../web-api-client';

/**
 * A parent's own portal (EDP-65): a child switcher, then the selected child's attendance and homework. Every child is read
 * from the server, which refuses a child not linked to the parent, so this page only chooses which linked child to show.
 */
@Component({
  selector: 'app-my-children-page',
  imports: [
    LocalDatePipe,
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    MatTabsModule,
    PageHeaderComponent,
    LoadingStateComponent,
    EmptyStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './my-children.page.html',
  styleUrl: './my-children.page.css',
})
export class MyChildrenPage {
  private readonly parents = inject(ParentsClient);

  protected readonly children = signal<readonly UserDetailsDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  protected readonly selectedId = signal<string | null>(null);
  protected readonly attendance = signal<readonly MyCourseAttendanceDto[] | null>(null);
  protected readonly attendanceError = signal<string | null>(null);
  protected readonly homework = signal<readonly MyHomeworkDto[] | null>(null);
  protected readonly homeworkError = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.parents.getMyChildren().subscribe({
      next: (children) => {
        this.children.set(children);
        if (children.length > 0 && this.selectedId() === null) {
          this.select(children[0].id);
        }
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Shows one child. Anything still loading for the previous child is cleared, and a late reply for it is ignored. */
  protected select(childId: string): void {
    this.selectedId.set(childId);
    this.attendance.set(null);
    this.attendanceError.set(null);
    this.homework.set(null);
    this.homeworkError.set(null);

    this.parents.getMyChildAttendance(childId).subscribe({
      next: (rows) => this.ifSelected(childId, () => this.attendance.set(rows)),
      error: (error: unknown) => this.ifSelected(childId, () => this.attendanceError.set(problemMessages(error)[0])),
    });
    this.parents.getMyChildHomework(childId).subscribe({
      next: (rows) => this.ifSelected(childId, () => this.homework.set(rows)),
      error: (error: unknown) => this.ifSelected(childId, () => this.homeworkError.set(problemMessages(error)[0])),
    });
  }

  protected fullName(child: UserDetailsDto): string {
    return `${child.firstName}${child.middleName ? ' ' + child.middleName : ''} ${child.lastName}`;
  }

  protected percentage(value: number | undefined): string {
    return value === undefined || value === null ? '-' : `${Math.round(value)}%`;
  }

  private ifSelected(childId: string, apply: () => void): void {
    if (this.selectedId() === childId) {
      apply();
    }
  }
}
