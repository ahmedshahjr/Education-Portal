import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { AchievementCategory, AvailableClubDto, MyAchievementDto, MyClubDto, StudentPortalClient } from '../../web-api-client';

/**
 * The clubs the signed-in student belongs to, and the achievements the student has been awarded (EDP-64). The server returns
 * only the student's own rows, on campuses the user may see in the Clubs module. Read only.
 */
@Component({
  selector: 'app-student-clubs-page',
  imports: [MatTableModule, MatButtonModule, MatCardModule, PageHeaderComponent, LoadingStateComponent, EmptyStateComponent, CalendarDatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './student-clubs.page.html',
  styleUrl: './student-clubs.page.css',
})
export class StudentClubsPage {
  private readonly studentPortal = inject(StudentPortalClient);

  protected readonly clubs = signal<readonly MyClubDto[] | null>(null);
  protected readonly achievements = signal<readonly MyAchievementDto[] | null>(null);
  protected readonly available = signal<readonly AvailableClubDto[] | null>(null);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.studentPortal.getMyClubs().subscribe({
      next: (items) => this.clubs.set(items),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
    this.studentPortal.getMyAchievements().subscribe({
      next: (items) => this.achievements.set(items),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
    this.studentPortal.getAvailableClubs().subscribe({
      next: (items) => this.available.set(items),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** Asks the coordinator to add the student to a club. The list is read again so the club shows as pending. */
  protected requestJoin(club: AvailableClubDto): void {
    this.loadError.set(null);
    this.studentPortal.requestClubJoin(club.id).subscribe({
      next: () => this.load(),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** The name of an achievement category, in the user's language. */
  protected categoryLabel(category: AchievementCategory): string {
    switch (category) {
      case AchievementCategory.Academic:
        return $localize`:@@studentClubs.categoryAcademic:Academic`;
      case AchievementCategory.Sports:
        return $localize`:@@studentClubs.categorySports:Sports`;
      case AchievementCategory.Arts:
        return $localize`:@@studentClubs.categoryArts:Arts`;
      case AchievementCategory.Leadership:
        return $localize`:@@studentClubs.categoryLeadership:Leadership`;
      case AchievementCategory.Community:
        return $localize`:@@studentClubs.categoryCommunity:Community`;
      default:
        return $localize`:@@studentClubs.categoryOther:Other`;
    }
  }
}
