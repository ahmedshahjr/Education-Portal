import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { problemMessages } from '../../core/http/problem-details';
import { ToastService } from '../../shared/services/toast.service';
import { ClassEnrolmentDto, EnrolStudentCommand, EnrolmentsClient, SetEnrolmentRollNumberCommand } from '../../web-api-client';
import { AcademicsLookups } from './academics-lookups.service';
import { offeringLabel, personName } from './academics.logic';

/** Enrols a student of the school in a class offering, and sets the roll number of each student in a class (EDP-61). */
@Component({
  selector: 'app-enrolments-panel',
  imports: [MatTableModule, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './enrolments-panel.component.html',
  styleUrl: './academics.css',
})
export class EnrolmentsPanelComponent implements OnInit {
  private readonly client = inject(EnrolmentsClient);
  private readonly toast = inject(ToastService);
  protected readonly lookups = inject(AcademicsLookups);

  protected readonly offeringLabel = offeringLabel;
  protected readonly personName = personName;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    studentId: ['', Validators.required],
    classOfferingId: ['', Validators.required],
  });

  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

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

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.client.enrolStudent(new EnrolStudentCommand({ studentId: value.studentId, classOfferingId: value.classOfferingId })).subscribe({
      next: () => {
        this.busy.set(false);
        this.form.reset({ studentId: '', classOfferingId: value.classOfferingId });
        this.toast.success($localize`:@@academics.enrolled:Student enrolled.`);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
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
