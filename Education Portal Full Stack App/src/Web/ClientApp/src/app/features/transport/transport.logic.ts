import { fitsDialog, FormSize } from '../../shared/components/entity-form/form-size';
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
export const DELAY_MIN_MINUTES = 1;
export const DELAY_MAX_MINUTES = 240;
export const DELAY_REASON_MAX_LENGTH = 200;

/** The forms the transport screens open. Each one is checked against the size rule (ADR-024) before it is a dialog. */
export type TransportFormKind = 'vehicle' | 'route' | 'stop' | 'assignVehicle' | 'delay';

/** The number of fields each form shows (a select counts as one). No form has a grid, so every one fits a dialog. */
export const TRANSPORT_FORM_SIZES: Record<TransportFormKind, FormSize> = {
  vehicle: { fields: 5, gridRows: 0 },
  route: { fields: 2, gridRows: 0 },
  stop: { fields: 3, gridRows: 0 },
  assignVehicle: { fields: 1, gridRows: 0 },
  delay: { fields: 2, gridRows: 0 },
};

/** True when a form of this kind fits a dialog (ADR-024). */
export function isDialogForm(kind: TransportFormKind): boolean {
  return fitsDialog(TRANSPORT_FORM_SIZES[kind]);
}

/** A calendar date (`DateOnly`, sent as midnight UTC) as `yyyy-MM-dd` for the list, or an empty text when there is none. */
export function calendarDateText(value: Date | null | undefined): string {
  return value ? dateKey(fromApiDate(value)) : '';
}
