import { catchError, concat, defer, EMPTY, Observable, throwError } from 'rxjs';
import { RequestSalaryChangeCommand, SetStaffSecureDetailsCommand, StaffProfilesClient } from '../../web-api-client';

export interface OnboardingPay {
  regionalStaffId: string | null;
  iban: string | null;
  monthlySalary: number | null;
}

/**
 * Saves the optional staff id, bank account and salary of a newly onboarded member (EDP-52), one after the other. The bank
 * account and the salary become requests that a second person approves. A refused staff id or bank account does not stop
 * the salary request; its error is reported after the salary has been sent.
 */
export function saveOnboardingExtras(client: StaffProfilesClient, id: string, pay: OnboardingPay): Observable<unknown> {
  const regionalStaffId = pay.regionalStaffId?.trim() || undefined;
  const iban = pay.iban?.trim() || undefined;
  const secure =
    regionalStaffId || iban ? client.setSecureDetails(id, new SetStaffSecureDetailsCommand({ id, regionalStaffId, iban })) : EMPTY;
  const salary = pay.monthlySalary ? client.requestSalaryChange(id, new RequestSalaryChangeCommand({ staffId: id, amount: pay.monthlySalary })) : EMPTY;
  return defer(() => {
    let refused: unknown;
    const secureFirst = secure.pipe(
      catchError((error: unknown) => {
        refused = error;
        return EMPTY;
      }),
    );
    return concat(secureFirst, salary, defer(() => (refused ? throwError(() => refused) : EMPTY)));
  });
}
