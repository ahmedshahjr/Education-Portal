import { AchievementCategory, ClubCategory } from '../../web-api-client';

/** The limits the server applies to a club and an achievement (EDP-62). The client mirrors them (AGENTS.md, client mirrors server validation). */
export const CLUB_NAME_MAX_LENGTH = 200;
export const CLUB_DESCRIPTION_MAX_LENGTH = 2000;
export const CLUB_SCHEDULE_MAX_LENGTH = 200;
/** The seats a club may have (EDP-62): a hard limit, mirrored from the server. */
export const CLUB_SEAT_CAPACITY_MIN = 1;
export const CLUB_SEAT_CAPACITY_MAX = 1000;
export const ACHIEVEMENT_TITLE_MAX_LENGTH = 150;
export const ACHIEVEMENT_REMARKS_MAX_LENGTH = 500;

export const ACHIEVEMENT_CATEGORIES: readonly AchievementCategory[] = [
  AchievementCategory.Academic,
  AchievementCategory.Sports,
  AchievementCategory.Arts,
  AchievementCategory.Leadership,
  AchievementCategory.Community,
  AchievementCategory.Other,
];

export const CLUB_CATEGORIES: readonly ClubCategory[] = [
  ClubCategory.Academic,
  ClubCategory.Sports,
  ClubCategory.Arts,
  ClubCategory.Service,
  ClubCategory.Technology,
  ClubCategory.Other,
];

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

/** The name of a club's category (EDP-62). */
export function clubCategoryLabel(category: ClubCategory): string {
  switch (category) {
    case ClubCategory.Academic:
      return $localize`:@@clubs.categoryAcademic:Academic`;
    case ClubCategory.Sports:
      return $localize`:@@clubs.categorySports:Sports`;
    case ClubCategory.Arts:
      return $localize`:@@clubs.categoryArts:Arts`;
    case ClubCategory.Service:
      return $localize`:@@clubs.categoryService:Service`;
    case ClubCategory.Technology:
      return $localize`:@@clubs.categoryTechnology:Technology`;
    default:
      return $localize`:@@clubs.categoryOther:Other`;
  }
}
