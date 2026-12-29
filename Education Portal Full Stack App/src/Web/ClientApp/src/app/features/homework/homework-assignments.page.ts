import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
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
 * The teacher's homework screen (EDP-61): publish an assignment to a course and see the homework already published to it.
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

  protected readonly courseId = signal('');
  /** The homework of the chosen course, or null while it is loading. */
  protected readonly list = signal<readonly AssignmentDto[] | null>(null);
  protected readonly listError = signal<string | null>(null);
  protected readonly editing = signal<Opened | null>(null);
  protected readonly graded = signal<Opened | null>(null);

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
    const courseId = this.courseId();
    if (courseId) this.loadList(courseId);
  }

  private loadList(courseId: string): void {
    this.list.set(null);
    this.listError.set(null);
    if (!courseId) return;
    this.assignments.getAssignments(courseId).subscribe({
      next: (rows) => this.list.set(rows),
      error: (error: unknown) => this.listError.set(problemMessages(error)[0]),
    });
  }
}
