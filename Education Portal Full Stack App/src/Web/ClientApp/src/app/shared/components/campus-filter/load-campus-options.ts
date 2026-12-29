import { WritableSignal } from '@angular/core';
import { CampusesClient } from '../../../web-api-client';
import { CampusOption } from './campus-filter.component';

/**
 * Loads the campuses the signed-in user may use into `campuses`. When there is exactly one, it is selected at once
 * through `select`, so a single-campus school never shows an empty page. A `requested` campus (from a link) is selected
 * instead when it is one of them.
 */
export function loadCampusOptions(
  client: CampusesClient,
  campuses: WritableSignal<readonly CampusOption[]>,
  select: (id: string) => void,
  requested: string | null = null,
): void {
  client.getCampuses().subscribe({
    next: (list) => {
      campuses.set(list.map((campus) => ({ id: campus.id, name: campus.name })));
      const linked = list.find((campus) => campus.id === requested) ?? (list.length === 1 ? list[0] : undefined);
      if (linked) {
        select(linked.id);
      }
    },
    error: () => campuses.set([]),
  });
}
