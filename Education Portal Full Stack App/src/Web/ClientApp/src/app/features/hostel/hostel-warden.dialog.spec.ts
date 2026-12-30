import { afterEach, describe, expect, it } from 'vitest';
import { expectCancelToAsk, renderFormDialog } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { pickOption } from '../../shared/testing/render-dialog';
import { HostelWardenData, HostelWardenDialog } from './hostel-warden.dialog';

const BUILDING = '0190f3a0-0000-7000-8000-000000000010';
const CAMPUS = '0190f3a0-0000-7000-8000-000000000003';
const STAFF = '0190f3a0-0000-7000-8000-000000000030';
const data: HostelWardenData = { buildingId: BUILDING, campusId: CAMPUS };
const WARDENS = `/api/Hostel/buildings/${BUILDING}/wardens`;

/** Opens the dialog with the staff list answered, the way the page opens it. */
async function open() {
  const dialog = renderFormDialog(HostelWardenDialog, data);
  dialog.http
    .expectOne((r) => r.url.startsWith('/api/StaffProfiles') && r.url.includes(`campusId=${CAMPUS}`))
    .flush(json([{ id: 'staff-profile-id', personId: STAFF, employeeCode: 'E-1', firstName: 'Omar', lastName: 'Staff' }]));
  await until(dialog.fixture, () => expect(dialog.fixture.componentInstance['loadingStaff']()).toBe(false));
  return dialog;
}

afterEach(() => {
  document.querySelectorAll('.cdk-overlay-container').forEach((node) => node.replaceChildren());
});

describe('HostelWardenDialog', () => {
  it('names the chosen member of staff by the person id the server expects', async () => {
    const { fixture, http, element, submit, close } = await open();
    await pickOption(element, 'staffId', 'Omar Staff');

    submit();

    const post = http.expectOne({ method: 'POST', url: WARDENS });
    expect(JSON.parse(post.request.body as string)).toEqual({ staffId: STAFF });
    post.flush(json(STAFF));
    await until(fixture, () => expect(close).toHaveBeenCalledWith(true));
  });

  it('sends nothing when no member of staff is chosen', async () => {
    const { http, submit, messages, close } = await open();

    submit();

    expect(messages()).toEqual(['Choose a member of staff.']);
    http.expectNone(WARDENS);
    expect(close).not.toHaveBeenCalled();
  });

  it('stays open with the reason when the server refuses the person', async () => {
    const { fixture, http, form, submit, messages, close } = await open();
    form.setValue({ staffId: STAFF });

    submit();
    http.expectOne(WARDENS).flush(json({ title: 'Validation', status: 400, errors: { StaffId: ['No verified police clearance.'] } }), { status: 400, statusText: 'Bad Request' });

    await until(fixture, () => expect(messages()).toEqual(['No verified police clearance.']));
    expect(close).not.toHaveBeenCalled();
  });

  it('asks before the choice is lost', async () => expectCancelToAsk(await open()));
});
