import { WritableSignal } from '@angular/core';
import { CampusesClient } from '../../../web-api-client';
import { CampusOption } from './campus-filter.component';

/**
 * Loads the campuses the signed-in user may use into `campuses`. When there is exactly one, it is selected at once
 * through `select`, so a single-campus school never shows an empty page.
 */
export function loadCampusOptions(
  client: CampusesClient,
  campuses: WritableSignal<readonly CampusOption[]>,
  select: (id: string) => void,
): void {
  client.getCampuses().subscribe({
    next: (list) => {
      campuses.set(list.map((campus) => ({ id: campus.id, name: campus.name })));
      if (list.length === 1) {
        select(list[0].id);
      }
    },
    error: () => campuses.set([]),
  });
}
