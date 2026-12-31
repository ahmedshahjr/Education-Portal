import { LeaveType } from '../../web-api-client';

export const LEAVE_TYPES: readonly LeaveType[] = [
  LeaveType.Annual,
  LeaveType.Sick,
  LeaveType.Casual,
  LeaveType.Parental,
  LeaveType.Unpaid,
];

/** The reason and the decision remarks are both capped at 500 characters on the server (EDP-57). */
export const LEAVE_TEXT_MAX_LENGTH = 500;
