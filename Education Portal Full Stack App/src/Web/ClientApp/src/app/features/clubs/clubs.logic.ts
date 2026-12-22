import { AchievementCategory, ClubCategory } from '../../web-api-client';

/** The limits the server applies to a club and an achievement (EDP-62). The client mirrors them (AGENTS.md, client mirrors server validation). */
export const CLUB_NAME_MAX_LENGTH = 100;
export const CLUB_SCHEDULE_MAX_LENGTH = 100;
export const CLUB_CAPACITY_MIN = 1;
export const CLUB_CAPACITY_MAX = 500;
export const ACHIEVEMENT_TITLE_MAX_LENGTH = 150;
export const ACHIEVEMENT_REMARKS_MAX_LENGTH = 500;

export const CLUB_CATEGORIES: readonly ClubCategory[] = [
  ClubCategory.Robotics,
  ClubCategory.Debate,
  ClubCategory.Sports,
  ClubCategory.Arts,
  ClubCategory.Other,
];

export const ACHIEVEMENT_CATEGORIES: readonly AchievementCategory[] = [
  AchievementCategory.Academic,
  AchievementCategory.Sports,
  AchievementCategory.Arts,
  AchievementCategory.Leadership,
  AchievementCategory.Community,
  AchievementCategory.Other,
];

/** The name of a club category, shown in the list and the form. */
export function clubCategoryLabel(category: ClubCategory): string {
  switch (category) {
    case ClubCategory.Robotics:
      return $localize`:@@clubs.categoryRobotics:Robotics`;
    case ClubCategory.Debate:
      return $localize`:@@clubs.categoryDebate:Debate`;
    case ClubCategory.Sports:
      return $localize`:@@clubs.categorySports:Sports`;
    case ClubCategory.Arts:
      return $localize`:@@clubs.categoryArts:Arts`;
    default:
      return $localize`:@@clubs.categoryOther:Other`;
  }
}

/** The name of an achievement category. */
export function achievementCategoryLabel(category: AchievementCategory): string {
  switch (category) {
    case AchievementCategory.Academic:
      return $localize`:@@clubs.achievementAcademic:Academic`;
    case AchievementCategory.Sports:
      return $localize`:@@clubs.achievementSports:Sports`;
    case AchievementCategory.Arts:
      return $localize`:@@clubs.achievementArts:Arts`;
    case AchievementCategory.Leadership:
      return $localize`:@@clubs.achievementLeadership:Leadership`;
    case AchievementCategory.Community:
      return $localize`:@@clubs.achievementCommunity:Community`;
    default:
      return $localize`:@@clubs.achievementOther:Other`;
  }
}

/** Seats still free in a club's roster (never below zero). */
export function seatsLeft(club: { readonly capacity: number; readonly members: number }): number {
  return Math.max(club.capacity - club.members, 0);
}

/** The clubs the list shows: the campus filter (null means all campuses) and inactive clubs only when asked for. */
export function visibleClubs<T extends { readonly campusId: string; readonly isActive: boolean }>(
  clubs: readonly T[],
  campusId: string | null,
  showInactive: boolean,
): readonly T[] {
  return clubs.filter((club) => (campusId === null || club.campusId === campusId) && (showInactive || club.isActive));
}
