/** The names of the school, staff and attendance KPI cards, by card key. A function, so the runtime translations are loaded first. */
export const schoolKpiLabels = (): Readonly<Record<string, string>> => ({
  'active-students': $localize`:@@dashboard.kpi.activeStudents:Active students`,
  'active-staff': $localize`:@@dashboard.kpi.activeStaff:Active staff`,
  'open-enquiries': $localize`:@@dashboard.kpi.openEnquiries:Open enquiries`,
  'teaching-staff': $localize`:@@dashboard.kpi.teachingStaff:Teaching staff`,
  'non-teaching-staff': $localize`:@@dashboard.kpi.nonTeachingStaff:Non-teaching staff`,
  'pending-leaves': $localize`:@@dashboard.kpi.pendingLeaves:Leave requests waiting`,
  'pending-mark-sheets': $localize`:@@dashboard.kpi.pendingMarkSheets:Mark sheets to approve`,
  'active-enrolments': $localize`:@@dashboard.kpi.activeEnrolments:Active enrolments`,
  'todays-absences': $localize`:@@dashboard.kpi.todaysAbsences:Absences today`,
  'attendance-rate': $localize`:@@dashboard.kpi.attendanceRate:Attendance today (%)`,
  'staff-attendance-rate': $localize`:@@dashboard.kpi.staffAttendanceRate:Staff attendance today (%)`,
  'expiring-clearances': $localize`:@@dashboard.kpi.expiringClearances:Expiring clearances and licences`,
});

/** The screen each school, staff and attendance KPI card drills into. */
export const SCHOOL_KPI_ROUTES: Readonly<Record<string, string>> = {
  'active-students': '/students',
  'active-staff': '/staff',
  'open-enquiries': '/admissions',
  'teaching-staff': '/staff',
  'non-teaching-staff': '/staff',
  'pending-leaves': '/staff-leave',
  'pending-mark-sheets': '/exam-terms',
  'active-enrolments': '/class-offerings',
  'todays-absences': '/attendance',
  'attendance-rate': '/attendance',
  'staff-attendance-rate': '/staff-attendance',
  'expiring-clearances': '/staff-clearances',
};
