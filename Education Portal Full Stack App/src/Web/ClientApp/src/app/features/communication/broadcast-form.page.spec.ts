import { describe, expect, it } from 'vitest';
import { expectFormRoute, renderFormPage } from '../../shared/testing/form-test-helpers';
import { json, until } from '../../shared/testing/http-test-helpers';
import { AccessRight, ModuleCode } from '../../web-api-client';
import { BroadcastFormPage } from './broadcast-form.page';

const COUNT = '/api/Broadcasts/recipient-count';

async function open() {
  const page = renderFormPage(BroadcastFormPage);
  page.http.expectOne((r) => r.url.startsWith(COUNT)).flush(json(3));
  await until(page.fixture, () => expect(page.element.textContent).toContain('This reaches 3 people.'));
  return page;
}

describe('BroadcastFormPage', () => {
  it('needs the Parent communication module and the Create right, and asks before typed changes are lost', async () => {
    await expectFormRoute('communication/new', ModuleCode.ParentCommunication, AccessRight.Create);
  });

  it('sends the message and goes back to the communication screen', async () => {
    const { fixture, http, element, form, submit, navigate } = await open();
    expect(element.querySelector('button[type="submit"]')!.textContent).toContain('Send by email');
    form.patchValue({ title: ' Exam week ', body: 'Exams start on Monday.' });

    submit();

    const post = http.expectOne({ method: 'POST', url: '/api/Broadcasts' });
    expect(JSON.parse(post.request.body as string)).toEqual({ title: 'Exam week', body: 'Exams start on Monday.', audience: 'All' });
    post.flush(json(3));
    await until(fixture, () => expect(navigate).toHaveBeenCalledWith(['/communication']));
  });

  it('recounts the people for the chosen audience, campus, class level and role', async () => {
    const { fixture, http, element, form } = await open();

    form.patchValue({ audience: 'Parents', campusId: 'c1', grade: 'Prep', roleId: 'r1' });

    const count = http.expectOne((r) => r.url.startsWith(COUNT));
    const asked = count.request.urlWithParams.toLowerCase();
    for (const part of ['audience=parents', 'campusid=c1', 'grade=prep', 'roleid=r1']) {
      expect(asked).toContain(part);
    }
    count.flush(json(12));
    await until(fixture, () => expect(element.textContent).toContain('This reaches 12 people.'));
  });

  it('sends nothing without a subject and says why', async () => {
    const { http, submit, messages } = await open();

    submit();

    expect(messages()).toEqual(['This field is required.']);
    http.expectNone((r) => r.method === 'POST');
  });

  it('keeps the message when the server refuses it', async () => {
    const { fixture, http, form, submit, messages, navigate } = await open();
    form.patchValue({ title: 'Exam week' });

    submit();
    http.expectOne({ method: 'POST', url: '/api/Broadcasts' }).flush(json({ title: 'Forbidden', status: 403 }), { status: 403, statusText: 'Forbidden' });

    await until(fixture, () => expect(messages()).toHaveLength(1));
    expect(form.getRawValue().title).toBe('Exam week');
    expect(navigate).not.toHaveBeenCalled();
  });
});
