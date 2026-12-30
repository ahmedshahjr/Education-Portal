import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { filter } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, ClassEnrolmentDto, EnrolmentsClient, ModuleCode, SetEnrolmentRollNumberCommand } from '../../web-api-client';
import { AcademicsLookups } from './academics-lookups.service';
import { offeringLabel } from './academics.logic';
import { EnrolStudentData, EnrolStudentDialog } from './enrol-student.dialog';

/** Enrols a student of the school in a class offering, and sets the roll number of each student in a class (EDP-61). */
@Component({
  selector: 'app-enrolments-panel',
  imports: [MatTableModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enrolments-panel.component.html',
  styleUrl: './academics.css',
})
export class EnrolmentsPanelComponent implements OnInit {
  private readonly client = inject(EnrolmentsClient);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);
  private readonly rights = inject(RightsService);
  protected readonly lookups = inject(AcademicsLookups);

  protected readonly offeringLabel = offeringLabel;
  protected readonly canEnrol = computed(() => this.rights.can(ModuleCode.AcademicSetup, AccessRight.Create));

  /** The class of the last student enrolled: the next one often joins the same class. */
  private lastClassId = '';

  /** The class whose roll numbers are shown, and its students. */
  protected readonly rollClassId = signal('');
  protected readonly rollRows = signal<readonly ClassEnrolmentDto[] | null>(null);
  protected readonly rollDrafts = signal<Readonly<Record<string, string>>>({});
  protected readonly rollError = signal<string | null>(null);
  protected readonly rollBusy = signal(false);

  ngOnInit(): void {
    this.lookups.loadOfferings();
    this.lookups.loadStudents();
  }

  protected openEnrol(): void {
    this.dialog
      .open<EnrolStudentDialog, EnrolStudentData, string>(EnrolStudentDialog, { ...FORM_DIALOG, data: { classOfferingId: this.lastClassId } })
      .afterClosed()
      .pipe(filter(Boolean))
      .subscribe((classOfferingId) => (this.lastClassId = classOfferingId));
  }

  /** Shows the students of the chosen class with their roll numbers. Needs the Exams View right on the class's campus. */
  protected loadRollNumbers(classOfferingId: string): void {
    this.rollClassId.set(classOfferingId);
    this.rollRows.set(null);
    this.rollError.set(null);
    if (!classOfferingId) {
      return;
    }

    this.client.getClassEnrolments(classOfferingId).subscribe({
      next: (rows) => {
        this.rollRows.set(rows);
        this.rollDrafts.set(Object.fromEntries(rows.map((r) => [r.enrolmentId ?? '', r.rollNumber ?? ''])));
      },
      error: (error: unknown) => this.rollError.set(problemMessages(error).join(' ')),
    });
  }

  protected setDraft(enrolmentId: string, value: string): void {
    this.rollDrafts.update((drafts) => ({ ...drafts, [enrolmentId]: value }));
  }

  /** Saves one roll number. A blank value clears it. The server checks the same rules and that the number is free in the class. */
  protected saveRollNumber(row: ClassEnrolmentDto): void {
    const enrolmentId = row.enrolmentId ?? '';
    const rollNumber = (this.rollDrafts()[enrolmentId] ?? '').trim();
    this.rollBusy.set(true);
    this.rollError.set(null);
    this.client.setRollNumber(new SetEnrolmentRollNumberCommand({ enrolmentId, rollNumber: rollNumber || undefined })).subscribe({
      next: () => {
        this.rollBusy.set(false);
        this.toast.success($localize`:@@academics.rollSaved:Roll number saved.`);
        this.loadRollNumbers(this.rollClassId());
      },
      error: (error: unknown) => {
        this.rollBusy.set(false);
        this.rollError.set(problemMessages(error).join(' '));
      },
    });
  }
}
