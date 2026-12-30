import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { AccessRight, ClubDto, StudentAchievementDto, StudentDirectoryItemDto } from '../../web-api-client';
import { achievementCategoryLabel } from './clubs.logic';
import { LogAchievementData, LogAchievementDialog } from './log-achievement.dialog';

/** The achievements logged against a club, with a button to log a new one. */
@Component({
  selector: 'app-club-achievements',
  imports: [MatButtonModule, CalendarDatePipe, HasRightDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './club-achievements.component.html',
  styleUrl: './club-lists.css',
})
export class ClubAchievementsComponent {
  private readonly dialog = inject(MatDialog);

  readonly club = input.required<ClubDto>();
  readonly achievements = input.required<readonly StudentAchievementDto[]>();
  readonly students = input.required<readonly StudentDirectoryItemDto[]>();
  readonly changed = output<void>();

  protected readonly moduleSetup = MODULE_CODES.academicSetup;
  protected readonly rightCreate = AccessRight.Create;
  protected readonly achievementLabel = achievementCategoryLabel;

  protected log(): void {
    const data: LogAchievementData = { club: this.club(), students: this.students() };
    this.dialog
      .open<LogAchievementDialog, LogAchievementData, boolean>(LogAchievementDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((saved) => {
        if (saved) {
          this.changed.emit();
        }
      });
  }
}
