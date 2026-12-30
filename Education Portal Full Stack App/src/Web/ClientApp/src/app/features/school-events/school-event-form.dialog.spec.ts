import { describe, expect, it, vi } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json } from '../../shared/testing/http-test-helpers';
import { SchoolEventFormDialog } from './school-event-form.dialog';

const typed = { title: ' Science fair ', description: '', startsAt: '2026-11-25T09:00', endsAt: '2026-11-25T12:00', audience: 'Staff' };

describe('SchoolEventFormDialog', () => {
  it('adds an event for an audience', async () => {
    const { http, form, submit, close } = renderFormDialog(SchoolEventFormDialog, null);
    form.setValue(typed);

    submit();

    const request = http.expectOne({ method: 'POST', url: '/api/SchoolEvents' });
    const body = JSON.parse(request.request.body as string);
    expect(body).toMatchObject({ title: 'Science fair', audience: 'Staff' });
    expect(new Date(body.startsAt).getTime()).toBe(new Date('2026-11-25T09:00').getTime());
    expect(new Date(body.endsAt).getTime()).toBe(new Date('2026-11-25T12:00').getTime());
    request.flush(json('e3'));
    await vi.waitFor(() => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no title', { title: '' }, 'This field is required.'],
    ['no start', { startsAt: '' }, 'This field is required.'],
    ['no end', { endsAt: '' }, 'This field is required.'],
    ['an end before the start', { endsAt: '2026-11-25T08:00' }, 'The event must end after it starts.'],
    ['an end at the moment it starts', { endsAt: '2026-11-25T09:00' }, 'The event must end after it starts.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = renderFormDialog(SchoolEventFormDialog, null);
    form.setValue({ ...typed, ...wrong });

    submit();

    http.expectNone((r) => r.method === 'POST');
    expect(messages()).toEqual([message]);
  });

  it('shows why the server refused the event and keeps what was typed', async () => {
    const { fixture, http, form, submit, messages, close } = renderFormDialog(SchoolEventFormDialog, null);
    form.setValue(typed);
    submit();

    http.expectOne((r) => r.method === 'POST').flush(json({ errors: { Title: ['The title is taken.'] } }), { status: 400, statusText: 'Bad Request' });

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(messages()).toEqual(['The title is taken.']);
    });
    expect(form.getRawValue()).toEqual(typed);
    expect(close).not.toHaveBeenCalled();
  });

  it('names every audience with its own label, and offers all of them', () => {
    const page = renderFormDialog(SchoolEventFormDialog, null).fixture.componentInstance;
    const labels = page['audiences'].map((audience) => page['audienceLabel'](audience));

    expect(labels.length).toBeGreaterThan(0);
    expect(labels.every((text) => text.length > 0)).toBe(true);
    expect(new Set(labels).size).toBe(labels.length);
  });

  it('asks before Cancel loses typed changes', async () => {
    await expectCancelToAsk(renderFormDialog(SchoolEventFormDialog, null));
  });
});
