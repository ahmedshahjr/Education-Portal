import { ChangeDetectionStrategy, Component, effect, inject, input, signal, untracked } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatTabsModule } from '@angular/material/tabs';
import { RouterLink } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { LoadingStateComponent } from '../../shared/components/loading-state/loading-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ClubDetailDto, ClubsClient, StudentDirectoryItemDto, StudentsClient } from '../../web-api-client';
import { ClubJoinRequestsListComponent } from '../club-join-requests/club-join-requests-list.component';
import { ClubAchievementsComponent } from './club-achievements.component';
import { ClubRosterComponent } from './club-roster.component';

/**
 * One club on its own page (EDP-62, EDP-124): roster, join requests and achievements, each on a tab. The server decides
 * whether the user may see the club: another school's or campus's club is refused.
 */
@Component({
  selector: 'app-club-profile-page',
  imports: [
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatTabsModule,
    PageHeaderComponent,
    LoadingStateComponent,
    ClubRosterComponent,
    ClubAchievementsComponent,
    ClubJoinRequestsListComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './club-profile.page.html',
})
export class ClubProfilePage {
  private readonly clubs = inject(ClubsClient);
  private readonly studentsClient = inject(StudentsClient);
  protected readonly clubTitle = $localize`:@@clubs.profileTitle:Club`;

  /** The club's public id, from the route. */
  readonly id = input.required<string>();

  protected readonly detail = signal<ClubDetailDto | null>(null);
  protected readonly students = signal<readonly StudentDirectoryItemDto[]>([]);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    effect(() => {
      const id = this.id();
      untracked(() => {
        this.detail.set(null);
        this.students.set([]);
        this.load(id);
      });
    });
  }

  /** Reads the club again, after a change on this page. */
  protected reload(): void {
    this.load(this.id());
  }

  private load(id: string): void {
    this.loadError.set(null);
    this.clubs.getClub(undefined, id).subscribe({
      next: (detail) => {
        const firstLoad = this.detail() === null;
        this.detail.set(detail);
        if (firstLoad) {
          this.loadStudents(detail.club.campusId);
        }
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** The students of the club's campus, to pick a member or an achiever from. */
  private loadStudents(campusId: string): void {
    this.studentsClient
      .getDirectory(undefined, campusId, undefined, undefined, undefined, undefined, undefined)
      .subscribe((students) => this.students.set(students));
  }
}
