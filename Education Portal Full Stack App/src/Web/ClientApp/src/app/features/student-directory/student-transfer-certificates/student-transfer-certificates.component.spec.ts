import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ToastService } from '../../../shared/services/toast.service';
import { API_BASE_URL } from '../../../web-api-client';
import { StudentTransferCertificatesComponent } from './student-transfer-certificates.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const setup = () => {
  TestBed.configureTestingModule({
    imports: [StudentTransferCertificatesComponent],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
    ],
  });
  const fixture = TestBed.createComponent(StudentTransferCertificatesComponent);
  fixture.componentRef.setInput('studentId', 'stu-1');
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
};

/** The client reads each response asynchronously, so the spec waits for the request before it answers it. */
const answerList = async (http: HttpTestingController, body: unknown) => {
  const request = await vi.waitFor(() => http.expectOne('/api/Students/stu-1/transfer-certificates'));
  request.flush(json(body));
};

describe('StudentTransferCertificatesComponent', () => {
  afterEach(() => vi.restoreAllMocks());

  it('lists the certificates the student was issued', async () => {
    const { fixture, http, element } = setup();
    await answerList(http, [{ number: 'TC-2026-0001', issuedOn: '2026-05-01' }]);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('TC-2026-0001');
    });
  });

  it('says so when no certificate has been issued', async () => {
    const { fixture, http, element } = setup();
    await answerList(http, []);

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.textContent).toContain('No transfer certificate has been issued');
    });
  });

  it('prints a certificate through the PDF endpoint and saves the file', async () => {
    const { fixture, http, element } = setup();
    await answerList(http, [{ number: 'TC-2026-0001', issuedOn: '2026-05-01' }]);
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element.querySelector('button')).not.toBeNull();
    });

    URL.createObjectURL = vi.fn(() => 'blob:certificate');
    URL.revokeObjectURL = vi.fn();
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
    element.querySelector('button')!.click();

    const request = await vi.waitFor(() => http.expectOne('/api/Students/stu-1/transfer-certificates/TC-2026-0001/pdf'));
    request.flush(new Blob(['%PDF-1.4'], { type: 'application/pdf' }));
    await vi.waitFor(() => expect(click).toHaveBeenCalledOnce());
    expect(URL.createObjectURL).toHaveBeenCalled();
  });
});
