import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';
import { CampusKind, CampusOverviewDto, SchoolCampusOverviewDto } from '../../../web-api-client';
import { OverviewChartsComponent } from './overview-charts.component';

const campus = (id: string, schoolName: string) =>
  new CampusOverviewDto({
    id,
    name: `${schoolName} ${id}`,
    code: id,
    kind: CampusKind.Main,
    stateName: undefined,
    cityName: undefined,
  });

const school = (
  name: string,
  isActive: boolean,
  campusCount: number,
  subscriptionStatus?: string
): SchoolCampusOverviewDto =>
  new SchoolCampusOverviewDto({
    id: `${name}-id`,
    name,
    domain: `${name.toLowerCase()}.localhost`,
    countryName: 'Pakistan',
    isActive,
    campuses: Array.from({ length: campusCount }, (_, i) => campus(`${name}-c${i}`, name)),
    subscriptionStatus: subscriptionStatus as unknown as SchoolCampusOverviewDto['subscriptionStatus'],
  });

function render(schools: SchoolCampusOverviewDto[]) {
  const fixture = TestBed.configureTestingModule({ imports: [OverviewChartsComponent] }).createComponent(OverviewChartsComponent);
  fixture.componentRef.setInput('schools', schools);
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('OverviewChartsComponent (integration)', () => {
  it('draws the status donut via ApexCharts component from real active and inactive counts', () => {
    const el = render([school('Alpha', true, 2), school('Beta', false, 1), school('Gamma', true, 3)]);

    const [activeDonut] = el.querySelectorAll('.mm-donut');
    expect(activeDonut.getAttribute('aria-label')).toContain('2 active and 1 inactive');
    expect(activeDonut.querySelector('.mm-donut__total')?.textContent?.trim()).toBe('3');
    const legend = [...activeDonut.querySelectorAll('.mm-chart-legend__value')].map((node) => node.textContent?.trim());
    expect(legend).toEqual(['2', '1']);
    expect(el.querySelector('svg.mm-donut__svg')).toBeNull();
  });

  it('draws the subscription donut from each school real subscription status', () => {
    const el = render([
      school('Alpha', true, 1, 'Trial'),
      school('Beta', true, 1, 'Active'),
      school('Gamma', true, 1, 'PastDue'),
      school('Delta', false, 1, 'Suspended'),
      school('Epsilon', true, 1),
      school('Zeta', true, 1, 'Cancelled'),
    ]);

    const [, subDonut] = el.querySelectorAll('.mm-donut');
    expect(subDonut.getAttribute('aria-label')).toContain('1 on trial, 1 on an active plan, 1 past due, 1 suspended, 1 cancelled and 1 with no subscription');
    const legend = [...subDonut.querySelectorAll('.mm-chart-legend__value')].map((node) => node.textContent?.trim());
    expect(legend).toEqual(['1', '1', '1', '1', '1', '1']);
  });

  it('lists campuses per school sorted by count', () => {
    const el = render([school('Alpha', true, 1), school('Beta', true, 4), school('Gamma', true, 2)]);
    const rows = [...el.querySelectorAll('.mm-bar-chart__row')];
    expect(rows.map((row) => row.querySelector('.mm-bar-chart__name')?.textContent?.trim())).toEqual(['Beta', 'Gamma', 'Alpha']);
    expect(rows.map((row) => row.querySelector('.mm-bar-chart__value')?.textContent?.trim())).toEqual(['4', '2', '1']);
  });

  it('folds schools past the eighth into one other-schools bar', () => {
    const many = Array.from({ length: 10 }, (_, i) => school(`School${i}`, true, 1));
    const elMany = render(many);
    const manyRows = elMany.querySelectorAll('.mm-bar-chart__row');
    expect(manyRows.length).toBe(9);
    expect(manyRows[8].querySelector('.mm-bar-chart__value')?.textContent?.trim()).toBe('2');
  });

  it('shows empty messages instead of empty charts when there are no schools', () => {
    const el = render([]);
    expect(el.querySelector('.mm-donut')).toBeNull();
    expect(el.textContent ?? '').toContain('No schools yet');
  });
});
