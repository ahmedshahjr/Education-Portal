import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { ToastService } from '../../shared/services/toast.service';
import {
  AchievementCategory,
  ClubDto,
  RecordStudentAchievementCommand,
  StudentAchievementDto,
  StudentAchievementsClient,
  StudentDirectoryItemDto,
} from '../../web-api-client';
import {
  ACHIEVEMENT_CATEGORIES,
  ACHIEVEMENT_REMARKS_MAX_LENGTH,
  ACHIEVEMENT_TITLE_MAX_LENGTH,
  achievementCategoryLabel,
} from './clubs.logic';

/** The achievements logged against a club, and logging a new one. */
@Component({
  selector: 'app-club-achievements',
  imports: [ReactiveFormsModule, MatButtonModule, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule, CalendarDatePipe],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './club-achievements.component.html',
  styleUrl: './club-forms.css',
})
export class ClubAchievementsComponent {
  private readonly client = inject(StudentAchievementsClient);
  private readonly toast = inject(ToastService);

  readonly club = input.required<ClubDto>();
  readonly achievements = input.required<readonly StudentAchievementDto[]>();
  readonly students = input.required<readonly StudentDirectoryItemDto[]>();
  readonly changed = output<void>();

  protected readonly achievementCategories = ACHIEVEMENT_CATEGORIES;
  protected readonly achievementLabel = achievementCategoryLabel;
  protected readonly limits = { title: ACHIEVEMENT_TITLE_MAX_LENGTH, remarks: ACHIEVEMENT_REMARKS_MAX_LENGTH };

  protected readonly achievementForm = inject(FormBuilder).group({
    studentId: [null as string | null, Validators.required],
    category: [AchievementCategory.Academic as AchievementCategory, Validators.required],
    title: ['', [Validators.required, Validators.maxLength(ACHIEVEMENT_TITLE_MAX_LENGTH)]],
    achievedOn: [null as Date | null, Validators.required],
    remarks: ['', Validators.maxLength(ACHIEVEMENT_REMARKS_MAX_LENGTH)],
  });

  protected logAchievement(): void {
    if (this.achievementForm.invalid) {
      this.achievementForm.markAllAsTouched();
      return;
    }
    const value = this.achievementForm.getRawValue();
    const command = new RecordStudentAchievementCommand({
      studentId: value.studentId!,
      campusId: this.club().campusId,
      clubId: this.club().id,
      category: value.category,
      title: value.title!.trim(),
      achievedOn: value.achievedOn!,
      remarks: value.remarks!.trim() || undefined,
    });
    this.client.recordAchievement(undefined, command).subscribe({
      next: () => {
        this.achievementForm.reset({ studentId: null, category: AchievementCategory.Academic, title: '', achievedOn: null, remarks: '' });
        this.changed.emit();
      },
      error: (error: unknown) => this.toast.error(problemMessages(error)[0]),
    });
  }
}
