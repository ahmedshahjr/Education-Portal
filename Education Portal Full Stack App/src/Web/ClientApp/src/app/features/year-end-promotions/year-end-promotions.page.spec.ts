import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it, vi } from 'vitest';
import { API_BASE_URL } from '../../web-api-client';
import { YearEndPromotionsPage } from './year-end-promotions.page';

const json = (body: unknown) => new Blob([JSON.stringify(body)], { type: 'application/json' });

const offering = (id: string, year: string) => ({
  id,
  campusId: 'main',
  level: 'Class1',
  academicYear: year,
  monthlyFee: 1000,
  admissionFee: null,
  currencyCode: 'USD',
  seatsTotal: 30,
  seatsAvailable: 30,
  status: 'Open',
  showFee: true,
});

const setup = () => {
  TestBed.configureTestingModule({
    imports: [YearEndPromotionsPage],
    providers: [provideHttpClient(), provideHttpClientTesting(), { provide: API_BASE_URL, useValue: '' }],
  });
  const fixture = TestBed.createComponent(YearEndPromotionsPage);
  return { fixture, http: TestBed.inject(HttpTestingController) };
};

describe('YearEndPromotionsPage', () => {
  it('lists the active students of the chosen class and sends the chosen decisions', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne(r => r.url === '/api/ClassOfferings').flush(json([offering('a', '2026-27'), offering('b', '2027-28')]));

    fixture.componentInstance['chooseSource']('a');
    http
      .expectOne(r => r.method === 'GET' && r.url.startsWith('/api/Enrolments'))
      .flush(json([
        { studentId: 's1', firstName: 'Ali', lastName: 'Khan', status: 'Active' },
        { studentId: 's2', firstName: 'Sara', lastName: 'Ahmed', status: 'Graduated' },
      ]));
    fixture.componentInstance['promoteToId'].set('b');
    fixture.detectChanges();

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Ali Khan');
    });
    expect(fixture.nativeElement.textContent).not.toContain('Sara Ahmed');
    expect(fixture.componentInstance['canSubmit']()).toBe(true);

    fixture.componentInstance['submit']();
    const post = http.expectOne('/api/Enrolments/promotions');
    expect(JSON.parse(post.request.body as string).decisions).toEqual([{ studentId: 's1', decision: 'Promote' }]);
    post.flush(json({ promoted: 1, repeated: 0, graduated: 0, skipped: 0 }));
    // The screen reads the class again after a promotion; answer that read so nothing is left pending.
    await vi.waitFor(async () => {
      await fixture.whenStable();
      http.expectOne(r => r.method === 'GET' && r.url.startsWith('/api/Enrolments')).flush(json([]));
    });
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Promoted 1, repeated 0, graduated 0, skipped 0.');
    });
  });

  it('will not submit a next-year class in the same academic year', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne(r => r.url === '/api/ClassOfferings').flush(json([offering('a', '2026-27'), offering('b', '2026-27')]));

    fixture.componentInstance['chooseSource']('a');
    http.expectOne(r => r.method === 'GET' && r.url.startsWith('/api/Enrolments')).flush(json([{ studentId: 's1', firstName: 'Ali', lastName: 'Khan', status: 'Active' }]));
    fixture.componentInstance['promoteToId'].set('b');
    fixture.detectChanges();

    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.componentInstance['targetError']()).toBe('year');
      expect(fixture.nativeElement.textContent).toContain('Ali Khan');
    });
    expect(fixture.componentInstance['canSubmit']()).toBe(false);
  });

  it('shows the roll, the current and target classes, the seats in the target class, and filters the source by year', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne(r => r.url === '/api/ClassOfferings').flush(json([offering('a', '2026-27'), { ...offering('b', '2027-28'), seatsAvailable: 25 }]));

    fixture.componentInstance['yearFilter'].set('2026-27');
    fixture.componentInstance['chooseSource']('a');
    http.expectOne(r => r.method === 'GET' && r.url.startsWith('/api/Enrolments')).flush(json([
      { studentId: 's1', firstName: 'Ali', lastName: 'Khan', rollNumber: '12', status: 'Active' },
    ]));
    fixture.componentInstance['promoteToId'].set('b');
    fixture.detectChanges();

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent as string;
      expect(text).toContain('12');
      expect(text).toContain('Seats in the next-year class: 5 of 30 taken');
    });
    expect(fixture.componentInstance['sourceClasses']().map((c: { id: string }) => c.id)).toEqual(['a']);
  });

  it('shows each student\'s final result and status, and sends the choice to read only the source year', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne(r => r.url === '/api/ClassOfferings').flush(json([offering('a', '2026-27'), offering('b', '2027-28'), offering('c', '2027-28')]));

    fixture.componentInstance['chooseSource']('a');
    http.expectOne(r => r.method === 'GET' && r.url.startsWith('/api/Enrolments')).flush(json([
      { studentId: 's1', firstName: 'Ali', lastName: 'Khan', status: 'Active', finalResult: 'Pass' },
      { studentId: 's2', firstName: 'Sara', lastName: 'Ahmed', status: 'Active', finalResult: 'Fail' },
      { studentId: 's3', firstName: 'Omar', lastName: 'Malik', status: 'Active', finalResult: 'Pending' },
    ]));
    fixture.componentInstance['promoteToId'].set('b');
    fixture.detectChanges();

    await vi.waitFor(() => {
      fixture.detectChanges();
      const text = fixture.nativeElement.textContent as string;
      expect(text).toContain('Pass');
      expect(text).toContain('Fail');
      expect(text).toContain('Active');
      expect(text).toContain('Results still pending: 1.');
    });
    // A failed student starts as Repeat, so the run waits for the class to repeat in; a pending one starts as Promote.
    expect(fixture.componentInstance['rows']().map((r: { choice: string }) => r.choice)).toEqual(['Promote', 'Repeat', 'Promote']);
    expect(fixture.componentInstance['canSubmit']()).toBe(false);
    fixture.componentInstance['repeatInId'].set('c');
    fixture.detectChanges();

    // The checkbox is clicked as a user would, and the Run promotion button sends what the checkbox holds.
    const element = fixture.nativeElement as HTMLElement;
    element.querySelector<HTMLInputElement>('mat-checkbox input[type="checkbox"]')!.click();
    fixture.detectChanges();
    expect(fixture.componentInstance['closeSourceYear']()).toBe(true);
    [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) => b.textContent?.includes('Run promotion'))!.click();
    const post = http.expectOne('/api/Enrolments/promotions');
    expect(JSON.parse(post.request.body as string).closeSourceYear).toBe(true);
    post.flush(json({ promoted: 2, repeated: 0, graduated: 0, skipped: 0 }));
    // Let the screen read the class again and show the result before the test ends, as the test above does.
    await vi.waitFor(async () => {
      await fixture.whenStable();
      http.match(r => r.method === 'GET' && r.url.startsWith('/api/Enrolments')).forEach(r => r.flush(json([])));
    });
    await vi.waitFor(async () => {
      await fixture.whenStable();
      fixture.detectChanges();
      expect(fixture.nativeElement.textContent).toContain('Promoted 2, repeated 0, graduated 0, skipped 0.');
    });
  });

  it('lists only the students of the chosen section and sends the next-year section', async () => {
    const { fixture, http } = setup();
    fixture.detectChanges();
    http.expectOne(r => r.url === '/api/ClassOfferings').flush(json([offering('a', '2026-27'), offering('b', '2027-28')]));

    fixture.componentInstance['chooseSource']('a');
    http.expectOne('/api/Sections/by-class/a').flush(json([{ id: 'a-east', name: 'East', studentIds: ['s2'] }]));
    http.expectOne(r => r.method === 'GET' && r.url.startsWith('/api/Enrolments')).flush(json([
      { studentId: 's1', firstName: 'Ali', lastName: 'Khan', status: 'Active' },
      { studentId: 's2', firstName: 'Sara', lastName: 'Ahmed', status: 'Active' },
    ]));
    fixture.componentInstance['choosePromoteTo']('b');
    http.expectOne('/api/Sections/by-class/b').flush(json([{ id: 'b-west', name: 'West', studentIds: [] }]));
    await vi.waitFor(() => expect(fixture.componentInstance['rows']().length).toBe(2));
    await vi.waitFor(() => expect(fixture.componentInstance['sourceSections']().length).toBe(1));
    await vi.waitFor(() => expect(fixture.componentInstance['promoteToSections']().length).toBe(1));

    fixture.componentInstance['sourceSectionId'].set('a-east');
    fixture.componentInstance['promoteToSectionId'].set('b-west');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).not.toContain('Ali Khan');
    expect(fixture.nativeElement.textContent).toContain('East');
    expect(fixture.nativeElement.textContent).toContain('West');
    fixture.componentInstance['submit']();
    const sent = JSON.parse(http.expectOne('/api/Enrolments/promotions').request.body as string);
    expect(sent.decisions).toEqual([{ studentId: 's2', decision: 'Promote' }]);
    expect(sent.promoteToSectionId).toBe('b-west');
  });
});
