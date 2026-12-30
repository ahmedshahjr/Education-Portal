import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { RightsService } from '../../core/rights/rights.service';
import { API_BASE_URL } from '../../web-api-client';
import { VoucherAttachmentsComponent } from './voucher-attachments.component';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });
const URL = '/api/JournalVouchers/v-1/attachments';
const FILE = { id: 'a-1', fileName: 'bill.pdf', contentType: 'application/pdf', sizeBytes: 10 };

describe('VoucherAttachmentsComponent', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<VoucherAttachmentsComponent>;

  async function request(url: string): Promise<TestRequest> {
    let found: TestRequest[] = [];
    await vi.waitFor(() => {
      found = http.match((r) => r.url === url);
      expect(found.length).toBe(1);
    });
    return found[0];
  }

  async function open(files: unknown[], mayAdd = true): Promise<void> {
    vi.spyOn(TestBed.inject(RightsService), 'can').mockReturnValue(mayAdd);
    fixture = TestBed.createComponent(VoucherAttachmentsComponent);
    fixture.componentRef.setInput('voucherId', 'v-1');
    fixture.componentRef.setInput('campusId', 'c-1');
    fixture.detectChanges();
    (await request(URL)).flush(json(files));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(element().querySelectorAll('li').length).toBe(files.length);
    });
  }

  const element = () => fixture.nativeElement as HTMLElement;

  function pick(file: File): void {
    const picker = element().querySelector('input[type=file]') as HTMLInputElement;
    Object.defineProperty(picker, 'files', { value: [file], configurable: true });
    picker.dispatchEvent(new Event('change'));
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists the documents with a download link', async () => {
    await open([FILE]);

    const link = element().querySelector('a')!;
    expect(link.textContent).toContain('bill.pdf');
    expect(link.getAttribute('href')).toContain(`${URL}/a-1`);
  });

  it('uploads a chosen file and reloads the list', async () => {
    await open([]);

    pick(new File(['%PDF-'], 'bill.pdf', { type: 'application/pdf' }));

    let post: TestRequest[] = [];
    await vi.waitFor(() => {
      post = http.match((r) => r.method === 'POST' && r.url === URL);
      expect(post.length).toBe(1);
    });
    expect((post[0].request.body as FormData).get('file')).toBeTruthy();
    post[0].flush(new Blob([]), { status: 204, statusText: 'No Content' });
    (await request(URL)).flush(json([FILE]));
  });

  it('refuses a wrong type and an oversized file before any request', async () => {
    await open([]);

    pick(new File(['x'], 'notes.txt', { type: 'text/plain' }));
    expect(element().querySelector('[role=alert]')!.textContent).toContain('PDF, PNG, JPEG or WebP');

    const large = new File(['x'], 'big.pdf', { type: 'application/pdf' });
    Object.defineProperty(large, 'size', { value: 10 * 1024 * 1024 + 1 });
    pick(large);
    expect(element().querySelector('[role=alert]')!.textContent).toContain('10 MB');
    http.expectNone((r) => r.method === 'POST');
  });

  it('offers no picker without the create right or when five are attached', async () => {
    await open([], false);
    expect(element().querySelector('input[type=file]')).toBeNull();

    fixture.destroy();
    await open(Array.from({ length: 5 }, (_, i) => ({ ...FILE, id: `a-${i}` })));
    expect(element().querySelector('input[type=file]')).toBeNull();
  });
});
