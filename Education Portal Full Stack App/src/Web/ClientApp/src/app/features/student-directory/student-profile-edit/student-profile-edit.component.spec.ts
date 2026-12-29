import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../../core/rights/rights.service';
import { ToastService } from '../../../shared/services/toast.service';
import { API_BASE_URL, AccessRight, Gender, StudentProfileDto } from '../../../web-api-client';
import { StudentProfileEditComponent } from './student-profile-edit.component';

const profile = {
  id: 'stu-1',
  firstName: 'Ali',
  lastName: 'Khan',
  dateOfBirth: new Date('2019-03-02'),
  gender: Gender.Male,
  fatherName: 'Imran Khan',
  nationality: 'Pakistani',
  address: 'House 4',
  city: 'Lahore',
  guardianPhone: '+923001234567',
} as StudentProfileDto;

const setup = (rights: readonly AccessRight[] = [AccessRight.Edit, AccessRight.Approve]) => {
  const toast = { success: vi.fn(), error: vi.fn() };
  TestBed.configureTestingModule({
    imports: [StudentProfileEditComponent],
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: API_BASE_URL, useValue: '' },
      { provide: ToastService, useValue: toast },
      { provide: RightsService, useValue: { can: (_module: unknown, right: AccessRight) => rights.includes(right) } },
    ],
  });
  const fixture = TestBed.createComponent(StudentProfileEditComponent);
  fixture.componentRef.setInput('profile', profile);
  fixture.detectChanges();
  return { fixture, component: fixture.componentInstance, http: TestBed.inject(HttpTestingController), toast };
};

describe('StudentProfileEditComponent', () => {
  it('shows nothing to a user without the Edit right', () => {
    const { fixture } = setup([]);

    expect(fixture.nativeElement.querySelector('button')).toBeNull();
  });

  it('locks the date of birth for a user without the Approve right, and still sends it unchanged', () => {
    const { component, http } = setup([AccessRight.Edit]);
    component['start']();

    expect(component['form'].controls.dateOfBirth.disabled).toBe(true);
    component['save']();

    const request = http.expectOne((r) => r.url === '/api/Students/stu-1' && r.method === 'PUT');
    expect(JSON.parse(request.request.body as string).dateOfBirth).toBe('2019-03-02');
  });

  it('saves the corrected values and reports success', async () => {
    const { component, http, toast } = setup();
    const saved = vi.fn();
    component.saved.subscribe(saved);
    component['start']();
    component['form'].patchValue({ city: ' Karachi ' });

    component['save']();
    const request = http.expectOne((r) => r.method === 'PUT');
    expect(JSON.parse(request.request.body as string)).toEqual(expect.objectContaining({ city: 'Karachi', studentId: 'stu-1' }));
    request.flush(new Blob([]), { status: 204, statusText: 'No Content' });

    await vi.waitFor(() => expect(saved).toHaveBeenCalledOnce());
    expect(toast.success).toHaveBeenCalled();
  });

  it('sends nothing while a value breaks a server rule', () => {
    const { component, http } = setup();
    component['start']();
    component['form'].patchValue({ guardianPhone: '12', lastName: '   ' });

    component['save']();

    http.expectNone((r) => r.method === 'PUT');
    expect(component['form'].controls.guardianPhone.hasError('phone')).toBe(true);
    expect(component['form'].controls.lastName.invalid).toBe(true);
  });
});
