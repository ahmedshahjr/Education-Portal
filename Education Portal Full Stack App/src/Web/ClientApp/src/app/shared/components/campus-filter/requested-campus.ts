import { inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

/**
 * The campus a link asked the screen to open on (`?campusId=`), for example a dashboard card drilled into with one campus
 * chosen. Call it in an injection context. The server still checks the user's right to that campus.
 */
export function requestedCampusId(): string | null {
  return inject(ActivatedRoute, { optional: true })?.snapshot.queryParamMap.get('campusId') ?? null;
}
