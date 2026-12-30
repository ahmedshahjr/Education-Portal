import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormDialogComponent } from '../../shared/components/entity-form/form-dialog.component';
import { AchievementCategory, ClubDto, RecordStudentAchievementCommand, StudentAchievementsClient, StudentDirectoryItemDto } from '../../web-api-client';
import { ACHIEVEMENT_CATEGORIES, ACHIEVEMENT_REMARKS_MAX_LENGTH, ACHIEVEMENT_TITLE_MAX_LENGTH, achievementCategoryLabel } from './clubs.logic';

export interface LogAchievementData {
  readonly club: Pick<ClubDto, 'id' | 'campusId' | 'name'>;
  /** The students of the club's campus. */
  readonly students: readonly StudentDirectoryItemDto[];
}

/** Logs what a student achieved with a club (EDP-62). */
@Component({
  selector: 'app-log-achievement-dialog',
  imports: [ReactiveFormsModule, FormDialogComponent, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './log-achievement.dialog.html',
})
export class LogAchievementDialog {
  protected readonly data = inject<LogAchievementData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<LogAchievementDialog, boolean>>(MatDialogRef);
  private readonly achievements = inject(StudentAchievementsClient);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly categories = ACHIEVEMENT_CATEGORIES;
  protected readonly categoryLabel = achievementCategoryLabel;
  protected readonly limits = { title: ACHIEVEMENT_TITLE_MAX_LENGTH, remarks: ACHIEVEMENT_REMARKS_MAX_LENGTH };
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    studentId: ['', Validators.required],
    category: [AchievementCategory.Academic as AchievementCategory],
    title: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(ACHIEVEMENT_TITLE_MAX_LENGTH)]],
    achievedOn: [null as Date | null, Validators.required],
    remarks: ['', Validators.maxLength(ACHIEVEMENT_REMARKS_MAX_LENGTH)],
  });

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    const command = new RecordStudentAchievementCommand({
      studentId: value.studentId,
      campusId: this.data.club.campusId,
      clubId: this.data.club.id,
      category: value.category,
      title: value.title.trim(),
      achievedOn: value.achievedOn!,
      remarks: value.remarks.trim() || undefined,
    });
    this.busy.set(true);
    this.errors.set([]);
    this.achievements.recordAchievement(undefined, command).subscribe({
      next: () => this.dialogRef.close(true),
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }
}
