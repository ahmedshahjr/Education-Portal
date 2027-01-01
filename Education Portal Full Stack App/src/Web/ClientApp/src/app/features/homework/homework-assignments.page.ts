import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute } from '@angular/router';
import { filter, Observable, Subscription, switchMap } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import { ArchiveAssignmentCommand, AssignmentDto, AssignmentsClient, CloseAssignmentCommand } from '../../web-api-client';
import { AcademicsLookups } from '../academics/academics-lookups.service';
import { HomeworkEditDialog } from './homework-edit.dialog';
import { HomeworkGradingComponent } from './homework-grading.component';
import { HomeworkListComponent } from './homework-list.component';

/** The homework opened for grading; a new object for every opening. */
interface Opened {
  readonly assignment: AssignmentDto;
}

/**
 * The teacher's homework screen (EDP-61): the homework already published, of all the teacher's courses or of one course.
 * Homework is published on its own page and edited in a dialog. A teacher grades the class and downloads the files students handed in.
 */
@Component({
  selector: 'app-homework-assignments-page',
  imports: [PageHeaderComponent, HomeworkListComponent, HomeworkGradingComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homework-assignments.page.html',
  styleUrls: ['../academics/academics.css'],
})
export class HomeworkAssignmentsPage {
  private readonly assignments = inject(AssignmentsClient);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);
  protected readonly lookups = inject(AcademicsLookups);
  private readonly query = inject(ActivatedRoute).snapshot.queryParamMap;
  private readonly destroyRef = inject(DestroyRef);
  private listRequest?: Subscription;

  /** The course listed, or empty for every course. Opened from a lesson on My Teaching Day (courseId=...), it is the lesson's (EDP-63). */
  protected readonly courseId = signal(this.query.get('courseId') ?? '');
  /** The homework to open once it is listed: the one just published, so worksheets can be attached to it straight away (EDP-61). */
  private openId = this.query.get('open');
  /** The homework listed, or null while it is loading. */
  protected readonly list = signal<readonly AssignmentDto[] | null>(null);
  protected readonly listError = signal<string | null>(null);
  protected readonly graded = signal<Opened | null>(null);

  constructor() {
    this.lookups.loadCourses();
    this.reloadList();
  }

  protected chooseCourse(courseId: string): void {
    this.courseId.set(courseId);
    this.reloadList();
  }

  protected openEdit(assignment: AssignmentDto): void {
    this.dialog
      .open<HomeworkEditDialog, AssignmentDto, boolean>(HomeworkEditDialog, { ...FORM_DIALOG, data: assignment })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe(() => this.reloadList());
  }

  protected openGrading(assignment: AssignmentDto): void {
    this.graded.set({ assignment });
  }

  /** Closes an assignment so it takes no more hand-ins, then shows the list again. It cannot be opened again, so it asks first. */
  protected closeHomework(assignment: AssignmentDto): void {
    this.askThen(
      assignment,
      $localize`:@@homework.closeTitle:Close this homework?`,
      $localize`:@@homework.closeMessage:Students can no longer hand in work. A closed homework cannot be opened again.`,
      $localize`:@@homework.closeConfirm:Close homework`,
      () => this.assignments.closeAssignment(new CloseAssignmentCommand({ assignmentId: assignment.id }))
    );
  }

  /** Archives an assignment: it leaves the list for good, and its hand-ins are kept. */
  protected archiveHomework(assignment: AssignmentDto): void {
    this.askThen(
      assignment,
      $localize`:@@homework.archiveTitle:Archive this homework?`,
      $localize`:@@homework.archiveMessage:It leaves this list and cannot be brought back. The work students handed in is kept.`,
      $localize`:@@homework.archiveConfirm:Archive homework`,
      () => this.assignments.archiveAssignment(new ArchiveAssignmentCommand({ assignmentId: assignment.id }))
    );
  }

  private askThen(assignment: AssignmentDto, title: string, message: string, confirmLabel: string, step: () => Observable<unknown>): void {
    this.confirmation
      .ask({ kind: 'warning', title, item: assignment.title, message, confirmLabel })
      .pipe(filter(Boolean), switchMap(step))
      .subscribe({ next: () => this.reloadList(), error: (error: unknown) => this.toast.error(error) });
  }

  protected reloadList(): void {
    this.list.set(null);
    this.listError.set(null);
    // A newer choice replaces a request still on its way, so an older answer never overwrites it.
    this.listRequest?.unsubscribe();
    this.listRequest = this.assignments.getAssignments(this.courseId() || undefined).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (rows) => {
        this.list.set(rows);
        const published = rows.find((row) => row.id === this.openId);
        this.openId = null;
        if (published) this.openGrading(published);
      },
      error: (error: unknown) => this.listError.set(problemMessages(error)[0]),
    });
  }
}
