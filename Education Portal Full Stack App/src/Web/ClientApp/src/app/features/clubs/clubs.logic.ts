import { AchievementCategory } from '../../web-api-client';

/** The limits the server applies to a club and an achievement (EDP-62). The client mirrors them (AGENTS.md, client mirrors server validation). */
export const CLUB_NAME_MAX_LENGTH = 200;
export const CLUB_DESCRIPTION_MAX_LENGTH = 2000;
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
