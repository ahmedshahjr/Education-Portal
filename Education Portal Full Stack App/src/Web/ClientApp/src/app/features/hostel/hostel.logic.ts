import { SchoolGenderPolicy } from '../../web-api-client';

/** Limits the hostel forms mirror from the server (HostelBuilding.NameMaxLength, HostelRoom.RoomNumberMaxLength). */
export const HOSTEL_BUILDING_NAME_MAX_LENGTH = 100;
export const HOSTEL_ROOM_NUMBER_MAX_LENGTH = 20;

/** The bed capacity is at least one (HostelRoom.Create). */
export const HOSTEL_BED_CAPACITY_MIN = 1;

/** The monthly rate cannot be negative (HostelRoom.Create). Empty means the room is not billed. */
export const HOSTEL_MONTHLY_RATE_MIN = 0;

/** Text for a gender policy, in the user's language. */
export function genderPolicyText(policy: SchoolGenderPolicy): string {
  switch (policy) {
    case SchoolGenderPolicy.BoysOnly:
      return $localize`:@@hostel.policy.boysOnly:Boys only`;
    case SchoolGenderPolicy.GirlsOnly:
      return $localize`:@@hostel.policy.girlsOnly:Girls only`;
    case SchoolGenderPolicy.CoEducation:
      return $localize`:@@hostel.policy.coEducation:Co-education`;
  }
}

/** The policies a building can take, in the order the form lists them. */
export const GENDER_POLICIES: readonly SchoolGenderPolicy[] = [
  SchoolGenderPolicy.BoysOnly,
  SchoolGenderPolicy.GirlsOnly,
  SchoolGenderPolicy.CoEducation,
];
