import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { fitsDialog, FormSize } from '../../shared/components/entity-form/form-size';
import { DriverCompliance } from '../../web-api-client';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';

/** Field limits of the transport screens, the same as the server's (Vehicle, TransportRoute, RouteStop, RouteDelay). The forms check them first. */
/** A value with at least one character that is not a space (the server trims names before it checks them). */
export const NOT_BLANK = /\S/;
export const PLATE_MAX_LENGTH = 20;
export const SEAT_CAPACITY_MIN = 1;
export const SEAT_CAPACITY_MAX = 200;
export const ROUTE_NAME_MAX_LENGTH = 200;
export const STOP_NAME_MAX_LENGTH = 200;
export const STOP_SEQUENCE_MIN = 1;
export const STOP_SEQUENCE_MAX = 100;
export const STOP_MONTHLY_FEE_MIN = 0;
export const STOP_MONTHLY_FEE_MAX = 100000;
export const DELAY_MIN_MINUTES = 1;
export const DELAY_MAX_MINUTES = 240;
export const DELAY_REASON_MAX_LENGTH = 200;

/** The forms the transport screens open. Each one is checked against the size rule (ADR-024) before it is a dialog. */
export type TransportFormKind = 'route' | 'stop' | 'assignVehicle' | 'delay' | 'rename';

/** The number of fields each form shows (a select counts as one). No form has a grid, so every one fits a dialog; a vehicle has seven and is a page. */
export const TRANSPORT_FORM_SIZES: Record<TransportFormKind, FormSize> = {
  route: { fields: 2, gridRows: 0 },
  stop: { fields: 4, gridRows: 0 },
  assignVehicle: { fields: 1, gridRows: 0 },
  delay: { fields: 2, gridRows: 0 },
  rename: { fields: 1, gridRows: 0 },
};

/** True when a form of this kind fits a dialog (ADR-024). */
export function isDialogForm(kind: TransportFormKind): boolean {
  return fitsDialog(TRANSPORT_FORM_SIZES[kind]);
}

/** A calendar date (`DateOnly`, sent as midnight UTC) as `yyyy-MM-dd` for the list, or an empty text when there is none. */
export function calendarDateText(value: Date | null | undefined): string {
  return value ? dateKey(fromApiDate(value)) : '';
}

/** The driver clearance state of a vehicle, in words for the vehicle list (EDP-71). The server works it out from HR's clearances. */
/** The conductor's compliance in words: the same clearances as a driver, with its own "no conductor" text (EDP-71). */
export function conductorStatusText(status: DriverCompliance): string {
  return status === DriverCompliance.NoDriver ? $localize`:@@transport.conductor.none:No conductor set` : driverStatusText(status);
}

/** A seat's state in words: active while it is open, ended once it has been closed (EDP-71). */
export function seatStateText(active: boolean): string {
  return active ? $localize`:@@transport.seat.active:Active` : $localize`:@@transport.seat.ended:Ended`;
}

export function driverStatusText(status: DriverCompliance): string {
  switch (status) {
    case DriverCompliance.NoDriver:
      return $localize`:@@transport.driver.none:No driver set`;
    case DriverCompliance.Cleared:
      return $localize`:@@transport.driver.cleared:Cleared`;
    case DriverCompliance.ExpiringSoon:
      return $localize`:@@transport.driver.expiringSoon:Expiring soon`;
    case DriverCompliance.Expired:
      return $localize`:@@transport.driver.expired:Clearance expired: blocked`;
    default:
      return '';
  }
}

/** The question before a vehicle is deleted, from the list or from its page. */
export function deleteVehicleQuestion(plateNumber: string): ConfirmDialogData {
  return {
    kind: 'delete',
    title: $localize`:@@transport.removeVehicleTitle:Delete this vehicle?`,
    item: plateNumber,
    message: $localize`:@@transport.removeVehicleMessage:The vehicle is removed from this campus. A vehicle that is on a route cannot be deleted.`,
    confirmLabel: $localize`:@@transport.removeVehicle:Delete`,
  };
}
