import { DataTableColumn } from '../../shared/components/data-table/data-table.component';
import { AttendanceLockChangeDto } from '../../web-api-client';
import { dateKey, fromApiDate } from '../academic-calendar/academic-calendar.logic';

/** The columns of a register's lock and unlock history (EDP-34). */
export function lockColumns(): DataTableColumn<AttendanceLockChangeDto>[] {
  return [
    { key: 'changedAt', header: $localize`:@@attendance.colChangedAt:Changed at`, valueFn: (c) => new Date(c.changedAt).toLocaleString() },
    { key: 'date', header: $localize`:@@attendance.colDate:Date`, valueFn: (c) => dateKey(fromApiDate(c.date)) },
    { key: 'state', header: $localize`:@@attendance.colLockState:State`, valueFn: (c) => (c.locked ? $localize`:@@attendance.stateLocked:Locked` : $localize`:@@attendance.stateUnlocked:Unlocked`) },
    { key: 'reason', header: $localize`:@@attendance.colReason:Reason`, valueFn: (c) => c.reason ?? '' },
    { key: 'by', header: $localize`:@@attendance.colChangedBy:Changed by`, valueFn: (c) => c.changedBy ?? $localize`:@@attendance.changedByAdministrator:School administrator` },
  ];
}
