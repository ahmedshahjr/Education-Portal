import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MyPayslipsPage } from './my-payslips.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const setup = () => {
  TestBed.configureTestingModule({
    imports: [MyPayslipsPage],
    providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
  });
  const fixture = TestBed.createComponent(MyPayslipsPage);
  const http = TestBed.inject(HttpTestingController);
  return { fixture, http };
};

describe('MyPayslipsPage', () => {
  it('lists my approved payslips with the month and the net pay', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne(r => r.url === '/api/TeacherPortal/my-payslips').flush(json([
      { runId: 'run-2', billingMonth: '2027-02-01T00:00:00Z', basic: 1000, allowances: 0, unpaidLeave: 0, loanDeductions: 0, netPay: 900, approvedAt: null },
    ]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent as string;
      expect(text).toContain('2027-02');
      expect(text).toContain('900.00');
    });
  });

  it('says so when there are no payslips yet', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne(r => r.url === '/api/TeacherPortal/my-payslips').flush(json([]));

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('No payslips yet');
    });
  });
});
