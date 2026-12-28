import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { configureSignedIn, json } from '../../testing/signed-in';
import { NewHouseholdFormComponent } from './new-household-form.component';

async function render() {
  const http = await configureSignedIn({ administrator: true, master: false, modules: [] });
  const fixture = TestBed.createComponent(NewHouseholdFormComponent);
  const created = vi.fn();
  fixture.componentInstance.created.subscribe(created);
  fixture.detectChanges();
  const element = fixture.nativeElement as HTMLElement;
  const submit = (code: string) => {
    const input = element.querySelector('input')!;
    input.value = code;
    input.dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    fixture.detectChanges();
  };
  return { http, element, submit, created };
}

describe('NewHouseholdFormComponent', () => {
  it('creates the household and reports its id', async () => {
    const { http, submit, created } = await render();

    submit(' hh-0042 ');

    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/Households');
    expect(JSON.parse(post.request.body)).toEqual({ code: 'hh-0042' });
    post.flush(json('h-1'));
    await vi.waitFor(() => expect(created).toHaveBeenCalledWith('h-1'));
  });

  it('refuses a code the server would refuse, without a request', async () => {
    const { http, element, submit } = await render();

    submit('-a');

    expect(element.textContent).toContain('Use 3 to 20 letters');
    http.expectNone((r) => r.method === 'POST');
  });
});
