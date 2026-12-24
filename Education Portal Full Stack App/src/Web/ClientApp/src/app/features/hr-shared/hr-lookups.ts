import { AbstractControl } from '@angular/forms';
import { WritableSignal } from '@angular/core';
import { ToastService } from '../../shared/services/toast.service';
import { CampusDto, CampusesClient, UserDetailsClient, UserDetailsDto } from '../../web-api-client';

/**
 * Loads the campuses into a list and selects the first one when no campus is chosen yet (HR screens, EDP-57, EDP-58).
 */
export function loadCampusesInto(
  campuses: CampusesClient,
  toast: ToastService,
  campusList: WritableSignal<readonly CampusDto[]>,
  campusControl: AbstractControl<string>,
): void {
  campuses.getCampuses().subscribe({
    next: (list) => {
      campusList.set(list);
      if (list.length > 0 && !campusControl.value) {
        campusControl.setValue(list[0].id);
      }
    },
    error: (error: unknown) => toast.error(error),
  });
}

/** Loads the people of the school into a list, for the staff pickers of the HR screens (EDP-57, EDP-58). */
export function loadStaffInto(people: UserDetailsClient, toast: ToastService, staffList: WritableSignal<readonly UserDetailsDto[]>): void {
  people.getUserDetails(undefined).subscribe({
    next: (list) => staffList.set(list),
    error: (error: unknown) => toast.error(error),
  });
}
