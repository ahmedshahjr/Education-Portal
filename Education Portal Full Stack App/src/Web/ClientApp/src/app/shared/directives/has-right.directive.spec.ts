import { Component } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { beforeEach, describe, expect, it } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL, AccessRight, ModuleCode } from '../../web-api-client';
import { HasRightDirective } from './has-right.directive';

@Component({
  selector: 'app-host',
  imports: [HasRightDirective],
  template: `<button id="create" *appHasRight="[campus, create]">Add campus</button>`,
})
class HostComponent {
  protected readonly campus = ModuleCode.Campus;
  protected readonly create = AccessRight.Create;
}

describe('HasRightDirective (integration)', () => {
  let fixture: ComponentFixture<HostComponent>;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HostComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(HostComponent);
  });

  it('shows the element when the user holds the right in the module', async () => {
    const loaded = firstValueFrom(TestBed.inject(RightsService).load());
    flushRights(http, { isParent: false, modules: [{ module: 'Campus', rights: [{ right: 'Create', allCampuses: true, campusIds: [] }] }] });
    await loaded;
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('#create')).not.toBeNull();
  });

  it('hides the element when the user lacks the right', async () => {
    const loaded = firstValueFrom(TestBed.inject(RightsService).load());
    flushRights(http, { isParent: false, modules: [{ module: 'Campus', rights: [{ right: 'View', allCampuses: true, campusIds: [] }] }] });
    await loaded;
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('#create')).toBeNull();
  });
});

/** The generated client reads the body as a Blob, so the response is flushed as one. */
function flushRights(http: HttpTestingController, body: unknown): void {
  http.expectOne('/api/Users/me/rights').flush(new Blob([JSON.stringify(body)], { type: 'application/json' }));
}
