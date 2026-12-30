import { describe, expect, it } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { HostelFormData, HostelFormDialog } from './hostel-form.dialog';

const empty: HostelFormData = { kind: 'building', campusId: 'c-1', buildingId: null, building: null, room: null };
const newRoom: HostelFormData = { ...empty, kind: 'room', buildingId: 'b-1' };
const editRoom: HostelFormData = { ...newRoom, room: { id: 'r-1', roomNumber: 'B-101', bedCapacity: 2, monthlyRate: 100 } };
const open = (data: HostelFormData) => renderFormDialog(HostelFormDialog, data);

describe('HostelFormDialog', () => {
  it.each([
    ['a building', empty, 'Add hostel building', { name: 'Boys House' }, 'POST', '/api/Hostel/buildings', { campusId: 'c-1', name: 'Boys House' }],
    ['a room', newRoom, 'Add room', { roomNumber: 'B-102', bedCapacity: 1 }, 'POST', '/api/Hostel/buildings/b-1/rooms', { roomNumber: 'B-102', bedCapacity: 1 }],
    ['an edited room', editRoom, 'Edit room', { bedCapacity: 3 }, 'PUT', '/api/Hostel/rooms/r-1', { roomNumber: 'B-101', bedCapacity: 3, monthlyRate: 100 }],
  ])('saves %s and closes', async (_, data, heading, value, method, url, body) => {
    const { fixture, http, element, form, submit, close } = open(data);
    expect(element.querySelector('h2')!.textContent).toBe(heading);
    form.patchValue(value);

    submit();

    const request = http.expectOne({ method, url });
    expect(JSON.parse(request.request.body as string)).toMatchObject(body);
    request.flush(method === 'POST' ? json('new') : null);
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it.each([
    ['a building without a name', empty, {}, 'Enter a building name.'],
    ['a negative meal rate', empty, { name: 'Boys House', monthlyMessRate: -1 }, 'The monthly meal rate cannot be negative.'],
    ['a room without a number', newRoom, {}, 'Enter a room number.'],
    ['a room with no beds', newRoom, { roomNumber: 'B-102', bedCapacity: 0 }, 'A room has at least one bed.'],
    ['an emptied number of beds', newRoom, { roomNumber: 'B-102', bedCapacity: null }, 'A room has at least one bed.'],
    ['a negative room rate', newRoom, { roomNumber: 'B-102', monthlyRate: -1 }, 'The monthly rate cannot be negative.'],
  ])('sends nothing for %s and says why', (_, data, value, message) => {
    const { http, form, submit, messages } = open(data);
    form.patchValue(value);

    submit();

    expect(messages()).toEqual([message]);
    http.expectNone(() => true);
  });

  it('asks before typed changes are lost', () => expectCancelToAsk(open(empty)));
});
