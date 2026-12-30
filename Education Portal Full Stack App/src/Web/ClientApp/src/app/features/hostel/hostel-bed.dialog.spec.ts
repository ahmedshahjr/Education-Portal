import { describe, expect, it } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { HostelBedData, HostelBedDialog } from './hostel-bed.dialog';

const room = (id: string, roomNumber: string, occupied: number) => ({ id, roomNumber, bedCapacity: 2, occupied, monthlyRate: null, currencyCode: undefined, currencyDecimals: 2 });
const data: HostelBedData = {
  mode: 'allocate',
  rooms: [room('r-1', 'B-101', 1), room('r-2', 'B-102', 2), room('r-3', 'B-103', 0)],
  currentRoomId: 'r-1',
  students: [{ id: 's-1', name: 'Ali Khan' }],
  studentId: null,
};
const filled = { studentId: 's-1', roomId: 'r-3', date: '2026-12-26' };
const open = (change: Partial<HostelBedData> = {}) => renderFormDialog(HostelBedDialog, { ...data, ...change });

describe('HostelBedDialog', () => {
  it.each([
    ['a new boarder: rooms with a free bed', {}, ['B-101', 'B-103']],
    ['a transfer: rooms with a free bed, not the room the boarder is in', { mode: 'transfer' as const, studentId: 's-1' }, ['B-103']],
  ])('offers for %s', (_, change, rooms) => {
    expect(open(change).fixture.componentInstance['targetRooms'].map((item) => item.roomNumber)).toEqual(rooms);
  });

  it.each([
    ['gives a bed', {}, 'Give a bed', { roomId: 'r-3', studentId: 's-1' }],
    ['transfers a boarder', { mode: 'transfer' as const, studentId: 's-1' }, 'Transfer to another bed', { toRoomId: 'r-3' }],
  ])('%s and closes', async (_, change, heading, body) => {
    const { fixture, http, element, form, submit, close } = open(change);
    expect(element.querySelector('h2')!.textContent).toBe(heading);
    form.setValue(filled);

    submit();

    const post = http.expectOne((r) => r.method !== 'GET');
    expect(JSON.parse(post.request.body as string)).toMatchObject(body);
    post.flush(json('a-1'));
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['no student', { studentId: '' }, 'Choose a student.'],
    ['no room', { roomId: '' }, 'Choose a room that has a free bed.'],
    ['no day', { date: '' }, 'Choose a day.'],
  ])('sends nothing for %s and says why', (_, wrong, message) => {
    const { http, form, submit, messages } = open();
    form.setValue({ ...filled, ...wrong });

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone(() => true);
  });

  it('asks before typed changes are lost', () => expectCancelToAsk(open()));
});
