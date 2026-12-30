import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subscription } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { ArchiveAssignmentCommand, AssignmentDto, AssignmentsClient, CloseAssignmentCommand } from '../../web-api-client';
import { HomeworkEditComponent } from './homework-edit.component';
import { HomeworkGradingComponent } from './homework-grading.component';
import { HomeworkListComponent } from './homework-list.component';
import { HomeworkPublishComponent } from './homework-publish.component';

/** The homework opened in a panel; a new object for every opening. */
interface Opened {
  readonly assignment: AssignmentDto;
}

/**
 * The teacher's homework screen (EDP-61): publish an assignment to a course and see the homework already published: all of
 * the teacher's courses, or the course chosen in the publish form.
 * The server checks the course belongs to the signed-in teacher (or an administrator) and the campus, and refuses a due date
 * before the publish time; the form shows the same rules first. A teacher grades the class and downloads the files students handed in.
 */
@Component({
  selector: 'app-homework-assignments-page',
  imports: [PageHeaderComponent, HomeworkPublishComponent, HomeworkListComponent, HomeworkEditComponent, HomeworkGradingComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homework-assignments.page.html',
  styleUrls: ['../academics/academics.css'],
})
export class HomeworkAssignmentsPage {
  private readonly assignments = inject(AssignmentsClient);
  private readonly toast = inject(ToastService);

  private readonly destroyRef = inject(DestroyRef);
  private listRequest?: Subscription;

  /** The course chosen in the publish form, or empty for every course. */
  protected readonly courseId = signal('');
  /** The homework listed, or null while it is loading. */
  protected readonly list = signal<readonly AssignmentDto[] | null>(null);
  protected readonly listError = signal<string | null>(null);
  protected readonly editing = signal<Opened | null>(null);
  protected readonly graded = signal<Opened | null>(null);

  constructor() {
    this.loadList('');
  }

  protected chooseCourse(courseId: string): void {
    this.courseId.set(courseId);
    this.loadList(courseId);
  }

  protected openEdit(assignment: AssignmentDto): void {
    this.editing.set({ assignment });
  }

  protected openGrading(assignment: AssignmentDto): void {
    this.graded.set({ assignment });
  }

  protected editSaved(): void {
    this.editing.set(null);
    this.reloadList();
  }

  /** Lists the course again and opens the homework just published, so worksheets can be attached to it straight away (EDP-61). */
  protected showPublished(courseId: string, assignmentId: string): void {
    this.loadList(courseId);
    this.assignments.getAssignments(courseId).subscribe({
      next: (rows) => {
        const published = rows.find((row) => row.id === assignmentId);
        if (published) this.openGrading(published);
      },
    });
  }

  /** Closes an assignment so it takes no more hand-ins, then shows the list again. */
  protected closeHomework(assignment: AssignmentDto): void {
    this.assignments.closeAssignment(new CloseAssignmentCommand({ assignmentId: assignment.id })).subscribe({
      next: () => this.reloadList(),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  /** Archives an assignment: it leaves the list, and its hand-ins are kept. */
  protected archiveHomework(assignment: AssignmentDto): void {
    this.assignments.archiveAssignment(new ArchiveAssignmentCommand({ assignmentId: assignment.id })).subscribe({
      next: () => this.reloadList(),
      error: (error: unknown) => this.toast.error(error),
    });
  }

  private reloadList(): void {
    this.loadList(this.courseId());
  }

  private loadList(courseId: string): void {
    this.list.set(null);
    this.listError.set(null);
    // A newer choice replaces a request still on its way, so an older answer never overwrites it.
    this.listRequest?.unsubscribe();
    this.listRequest = this.assignments.getAssignments(courseId || undefined).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (rows) => this.list.set(rows),
      error: (error: unknown) => this.listError.set(problemMessages(error)[0]),
    });
  }
}
