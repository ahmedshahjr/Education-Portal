import { DataTableColumn } from '../../shared/components/data-table/data-table.component';
import { AttendanceCorrectionDto } from '../../web-api-client';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';
import { attendanceStatusLabel } from './attendance-register.logic';

/** The columns of the correction log (EDP-34), shared by the audit log page and a register's audit dialog. */
export function correctionColumns(
  sectionLabel: (sectionId: string, name: string) => string
): DataTableColumn<AttendanceCorrectionDto>[] {
  return [
    { key: 'changedAt', header: $localize`:@@attendance.colChangedAt:Changed at`, valueFn: (c) => new Date(c.changedAt).toLocaleString() },
    { key: 'campus', header: $localize`:@@attendance.colCampus:Campus`, valueFn: (c) => c.campusName },
    { key: 'section', header: $localize`:@@attendance.colSection:Section`, valueFn: (c) => sectionLabel(c.sectionId, c.sectionName) },
    { key: 'date', header: $localize`:@@attendance.colDate:Date`, valueFn: (c) => dateKey(fromApiDate(c.date)) },
    { key: 'student', header: $localize`:@@attendance.colStudent:Student`, valueFn: (c) => c.studentName },
    { key: 'change', header: $localize`:@@attendance.colChange:Change`, valueFn: (c) => `${attendanceStatusLabel(c.oldStatus)} → ${attendanceStatusLabel(c.newStatus)}` },
    { key: 'reason', header: $localize`:@@attendance.colReason:Reason`, valueFn: (c) => c.reason },
    { key: 'by', header: $localize`:@@attendance.colChangedBy:Changed by`, valueFn: (c) => c.changedBy ?? $localize`:@@attendance.changedByAdministrator:School administrator` },
  ];
}
