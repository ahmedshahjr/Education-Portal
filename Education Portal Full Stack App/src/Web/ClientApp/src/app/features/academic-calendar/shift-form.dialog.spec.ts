import { describe, expect, it, vi } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { ShiftFormData, ShiftFormDialog } from './shift-form.dialog';

const campuses = [
  { id: 'campus-1', name: 'North' },
  { id: 'campus-2', name: 'South' },
];
const adding: ShiftFormData = { campuses, campusId: 'campus-2', shift: null };
const typed = { name: 'Afternoon', startTime: '12:00', endTime: '16:00' };

describe('ShiftFormDialog', () => {
  it('adds a shift to the chosen campus with full times', async () => {
    const { http, form, submit, close } = renderFormDialog(ShiftFormDialog, adding);
    form.patchValue(typed);

    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/Shifts' });
    expect(JSON.parse(request.request.body as string)).toEqual({ campusId: 'campus-2', name: 'Afternoon', startTime: '12:00:00', endTime: '16:00:00' });
    request.flush(json('s3'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no campus', { campusId: '' }, 'This field is required.'],
    ['no name', { name: '' }, 'This field is required.'],
    ['no start', { startTime: '' }, 'This field is required.'],
    ['no end', { endTime: '' }, 'This field is required.'],
    ['an end before the start', { startTime: '16:00', endTime: '09:00' }, 'The end time must be after the start time.'],
    ['an end at the moment it starts', { startTime: '09:00', endTime: '09:00' }, 'The end time must be after the start time.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = renderFormDialog(ShiftFormDialog, adding);
    form.patchValue({ ...typed, ...wrong });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toEqual([message]);
  });

  it('edits a shift in its own campus, shows why the server refused it and keeps what was typed', async () => {
    const shift = { id: 's1', campusId: 'campus-1', name: 'Morning', startTime: '08:00:00', endTime: '13:00:00' };
    const { fixture, http, form, submit, messages, close } = renderFormDialog(ShiftFormDialog, { ...adding, shift });
    expect(form.getRawValue()).toEqual({ campusId: 'campus-1', name: 'Morning', startTime: '08:00', endTime: '13:00' });
    expect(form.controls['campusId'].disabled).toBe(true);
    form.patchValue({ name: 'Evening' });

    submit();

    const request = http.expectOne({ method: 'PUT', url: '/api/Shifts/s1' });
    expect(JSON.parse(request.request.body as string)).toEqual({ name: 'Evening', startTime: '08:00:00', endTime: '13:00:00' });
    request.flush(json({ errors: { Name: ['The campus has a shift with this name.'] } }), { status: 400, statusText: 'Bad Request' });
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toContain('The campus has a shift with this name.');
    });
    expect(form.getRawValue().name).toBe('Evening');
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before Cancel loses typed changes', async () => {
    await expectCancelToAsk(renderFormDialog(ShiftFormDialog, adding));
  });
});
