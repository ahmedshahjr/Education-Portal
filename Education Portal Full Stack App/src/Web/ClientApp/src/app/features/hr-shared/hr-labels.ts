import { StaffTrack } from '../../web-api-client';

/**
 * The translated name of a staff track (EDP-57, EDP-56). The generated client types the nullable enum columns as untyped
 * values, so the value is read as text; a value the page does not know is shown as it came.
 */
export function staffTrackLabel(value: unknown): string {
  const track = typeof value === 'string' ? value : null;
  switch (track) {
    case StaffTrack.Teaching:
      return $localize`:@@staffAttendance.track.teaching:Teaching`;
    case StaffTrack.NonTeaching:
      return $localize`:@@staffAttendance.track.nonTeaching:Non-teaching`;
    default:
      return track ?? '';
  }
}
