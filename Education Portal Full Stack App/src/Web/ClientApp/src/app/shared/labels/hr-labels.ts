import { LeaveStatus, LeaveType, StaffAttendanceStatus } from '../../web-api-client';

/** The leave type's name, shared by the HR leave page and the teacher's own pages. */
export function leaveTypeLabel(type: LeaveType): string {
  switch (type) {
    case LeaveType.Annual:
      return $localize`:@@staffLeave.type.annual:Annual`;
    case LeaveType.Sick:
      return $localize`:@@staffLeave.type.sick:Sick`;
    case LeaveType.Casual:
      return $localize`:@@staffLeave.type.casual:Casual`;
    case LeaveType.Parental:
      return $localize`:@@staffLeave.type.parental:Parental`;
    case LeaveType.Unpaid:
      return $localize`:@@staffLeave.type.unpaid:Unpaid`;
  }
}

/** The state of a leave application, shared by the HR leave page and the teacher's own pages. */
export function leaveStatusLabel(status: LeaveStatus): string {
  switch (status) {
    case LeaveStatus.Pending:
      return $localize`:@@staffLeave.status.pending:Pending`;
    case LeaveStatus.Approved:
      return $localize`:@@staffLeave.status.approved:Approved`;
    case LeaveStatus.Rejected:
      return $localize`:@@staffLeave.status.rejected:Rejected`;
    case LeaveStatus.Cancelled:
      return $localize`:@@staffLeave.status.cancelled:Cancelled`;
  }
}

/** The state of one staff day, shared by the attendance register and the teacher's own pages. */
export function staffAttendanceLabel(status: StaffAttendanceStatus): string {
  switch (status) {
    case StaffAttendanceStatus.Present:
      return $localize`:@@staffAttendance.status.present:Present`;
    case StaffAttendanceStatus.Absent:
      return $localize`:@@staffAttendance.status.absent:Absent`;
    case StaffAttendanceStatus.Late:
      return $localize`:@@staffAttendance.status.late:Late`;
    case StaffAttendanceStatus.HalfDay:
      return $localize`:@@staffAttendance.status.halfDay:Half day`;
    case StaffAttendanceStatus.OnLeave:
      return $localize`:@@staffAttendance.status.onLeave:On leave`;
  }
}
