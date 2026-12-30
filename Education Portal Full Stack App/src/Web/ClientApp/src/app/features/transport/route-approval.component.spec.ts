import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { RouteApprovalComponent } from './route-approval.component';

const PENDING = { pendingSince: new Date('2026-12-30T08:00:00Z'), approvedAt: undefined, changeNumber: 3, changedByMe: false };

describe('RouteApprovalComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<RouteApprovalComponent>;

  const element = () => fixture.nativeElement as HTMLElement;
  const button = () => element().querySelector('button');

  function render(approval: object, mayApprove = true): void {
    vi.spyOn(TestBed.inject(RightsService), 'can').mockReturnValue(mayApprove);
    fixture = TestBed.createComponent(RouteApprovalComponent);
    fixture.componentRef.setInput('routeId', 'r-1');
    fixture.componentRef.setInput('campusId', 'c-1');
    fixture.componentRef.setInput('approval', approval);
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('approves the changes the user saw and tells the page to reload', async () => {
    render(PENDING);
    const changed = vi.fn();
    fixture.componentInstance.changed.subscribe(changed);

    button()!.click();

    let post: TestRequest[] = [];
    await vi.waitFor(() => {
      post = http.match((r) => r.method === 'POST' && r.url === '/api/Transport/routes/r-1/approve');
      expect(post.length).toBe(1);
    });
    expect(JSON.parse(post[0].request.body as string)).toEqual({ changeNumber: 3 });
    post[0].flush(new Blob([]), { status: 204, statusText: 'No Content' });
    await vi.waitFor(() => expect(changed).toHaveBeenCalled());
  });

  it('offers no button to whoever made a change, or without the right', () => {
    render({ ...PENDING, changedByMe: true });
    expect(button()).toBeNull();
    expect(element().textContent).toContain('someone else');

    fixture.destroy();
    render(PENDING, false);
    expect(button()).toBeNull();
    expect(element().textContent).toContain('waiting for approval');
  });

  it('shows when the changes were approved', () => {
    render({ pendingSince: undefined, approvedAt: new Date('2026-12-30T09:00:00Z'), changeNumber: 3, changedByMe: false });

    expect(button()).toBeNull();
    expect(element().textContent).toContain('approved on');
  });
});
