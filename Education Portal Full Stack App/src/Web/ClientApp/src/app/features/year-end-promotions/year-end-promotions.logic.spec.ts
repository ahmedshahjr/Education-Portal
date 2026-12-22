import { choiceCounts, repeatClassMissing, targetProblem } from './year-end-promotions.logic';

describe('year-end promotion rules', () => {
  const source = { id: 'a', campusId: 'main', academicYear: '2026-27' };

  it('accepts a target on the same campus in another year', () => {
    expect(targetProblem(source, { id: 'b', campusId: 'main', academicYear: '2027-28' })).toBeNull();
  });

  it('refuses a target on another campus', () => {
    expect(targetProblem(source, { id: 'b', campusId: 'north', academicYear: '2027-28' })).toBe('campus');
  });

  it('refuses a target in the same academic year', () => {
    expect(targetProblem(source, { id: 'b', campusId: 'main', academicYear: '2026-27' })).toBe('year');
  });

  it('asks for a repeat class only when a student repeats', () => {
    expect(repeatClassMissing(['Promote', 'Repeat'], null)).toBe(true);
    expect(repeatClassMissing(['Promote', 'Repeat'], 'c')).toBe(false);
    expect(repeatClassMissing(['Promote', 'Graduate'], null)).toBe(false);
  });

  it('counts each choice', () => {
    expect(choiceCounts(['Promote', 'Promote', 'Graduate'])).toEqual({ Promote: 2, Repeat: 0, Graduate: 1 });
  });
});
