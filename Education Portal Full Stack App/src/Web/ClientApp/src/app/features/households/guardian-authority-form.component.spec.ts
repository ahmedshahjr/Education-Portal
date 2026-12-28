import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { configureSignedIn, json } from '../../testing/signed-in';
import { GuardianAuthorityFormComponent } from './guardian-authority-form.component';

const link = {
  guardianId: 'g-1',
  guardianName: 'Hina Khan',
  studentId: 's-1',
  studentName: 'Ali Khan',
  hasLegalCustody: true,
  canCollectStudent: false,
  receivesAcademicNotices: false,
  receivesFinancialNotices: true,
};

describe('GuardianAuthorityFormComponent', () => {
  it('starts from the flags the guardian has and saves the changed ones', async () => {
    const http = await configureSignedIn({ administrator: true, master: false, modules: [] });
    const fixture = TestBed.createComponent(GuardianAuthorityFormComponent);
    fixture.componentRef.setInput('guardians', [link]);
    const saved = vi.fn();
    fixture.componentInstance.saved.subscribe(saved);
    fixture.detectChanges();
    const { form } = fixture.componentInstance as unknown as {
      form: { controls: { link: { setValue(v: unknown): void }; canCollectStudent: { setValue(v: boolean): void } } };
    };

    form.controls.link.setValue(link);
    form.controls.canCollectStudent.setValue(true);
    (fixture.nativeElement as HTMLElement).querySelector('form')!.dispatchEvent(new Event('submit'));

    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/UserDetails/g-1/children/s-1/authority');
    expect(JSON.parse(put.request.body)).toEqual({
      parentId: 'g-1',
      studentId: 's-1',
      hasLegalCustody: true,
      canCollectStudent: true,
      receivesAcademicNotices: false,
      receivesFinancialNotices: true,
    });
    put.flush(json(null), { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => expect(saved).toHaveBeenCalled());
  });
});
