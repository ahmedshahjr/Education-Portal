import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { MyHomeworkQueueComponent } from './my-homework-queue.component';

/** A JSON body sent as a Blob, as the generated client expects for these calls. */
const body = (value: unknown) => new Blob([JSON.stringify(value)], { type: 'application/json' });

const ROWS = [
  { id: 'a1', courseId: 'c1', courseName: 'Math', title: 'Fractions worksheet', dueAt: '2026-12-30T08:00:00Z', isClosed: false, submitted: 2, ungraded: 1, total: 30 },
  { id: 'a2', courseId: 'c1', courseName: 'Math', title: 'Ratios quiz', dueAt: '2027-01-05T08:00:00Z', isClosed: false, submitted: 4, ungraded: 0, total: 30 },
  { id: 'a3', courseId: 'c1', courseName: 'Math', title: 'Decimals', dueAt: '2027-01-10T08:00:00Z', isClosed: false, submitted: 0, ungraded: 0, total: 30 },
];

function render() {
  TestBed.configureTestingModule({
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(MyHomeworkQueueComponent);
  const http = TestBed.inject(HttpTestingController);
  fixture.detectChanges();
  return { fixture, http, element: fixture.nativeElement as HTMLElement };
}

async function choose(fixture: ComponentFixture<MyHomeworkQueueComponent>, option: string) {
  const select = await TestbedHarnessEnvironment.loader(fixture).getHarness(MatSelectHarness);
  await select.clickOptions({ text: option });
}

function rowTitles(element: HTMLElement): string[] {
  return Array.from(element.querySelectorAll('tbody tr')).map((row) => row.querySelector('td')?.textContent?.trim() ?? '');
}

describe('MyHomeworkQueueComponent', () => {
  it('asks the server for my homework queue', () => {
    const { http } = render();

    const request = http.expectOne('/api/Assignments/my-queue');
    expect(request.request.method).toBe('GET');
    request.flush(body([]));
  });

  it('lists the assignments in the order the server gives them, with submitted counts and status', async () => {
    const { http, fixture, element } = render();

    http.expectOne('/api/Assignments/my-queue').flush(body(ROWS));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(rowTitles(element)).toEqual(['Fractions worksheet', 'Ratios quiz', 'Decimals']);
    });

    const rows = element.querySelectorAll('tbody tr');
    expect(rows[0].textContent).toContain('2 / 30');
    expect(rows[0].textContent).toContain('Needs grading');
    expect(rows[1].textContent).toContain('Graded');
    expect(rows[2].textContent).toContain('Open');
  });

  it('narrows the list to the chosen status and offers a Material filter', async () => {
    const { http, fixture, element } = render();

    http.expectOne('/api/Assignments/my-queue').flush(body(ROWS));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(rowTitles(element)).toHaveLength(3);
    });

    await choose(fixture, 'Needs grading');
    fixture.detectChanges();

    expect(rowTitles(element)).toEqual(['Fractions worksheet']);
  });

  it('says so when no homework matches the filter', async () => {
    const { http, fixture, element } = render();

    http.expectOne('/api/Assignments/my-queue').flush(body([ROWS[2]]));
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(rowTitles(element)).toHaveLength(1);
    });

    await choose(fixture, 'Graded');
    fixture.detectChanges();

    expect(element.textContent).toContain('No homework matches this filter.');
  });
});
