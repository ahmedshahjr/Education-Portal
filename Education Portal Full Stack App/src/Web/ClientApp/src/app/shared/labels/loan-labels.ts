import { EmployeeLoanStatus } from '../../web-api-client';

/** The translated name of an employee loan's state (EDP-58). */
export function employeeLoanStatusLabel(status: EmployeeLoanStatus): string {
  switch (status) {
    case EmployeeLoanStatus.Pending:
      return $localize`:@@employeeLoans.status.pending:Pending`;
    case EmployeeLoanStatus.Active:
      return $localize`:@@employeeLoans.status.active:Active`;
    case EmployeeLoanStatus.Settled:
      return $localize`:@@employeeLoans.status.settled:Settled`;
    case EmployeeLoanStatus.Rejected:
      return $localize`:@@employeeLoans.status.rejected:Rejected`;
  }
}
