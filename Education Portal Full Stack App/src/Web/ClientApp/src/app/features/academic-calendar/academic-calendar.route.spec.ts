import { describe, it } from 'vitest';
import { expectFormRoute } from '../../shared/testing/form-test-helpers';
import { AccessRight, ModuleCode } from '../../web-api-client';

describe('academic calendar form routes', () => {
  it.each([
    ['academic-calendar/holidays/new', AccessRight.Create],
    ['academic-calendar/holidays/:holidayId/edit', AccessRight.Edit],
    ['academic-calendar/events/new', AccessRight.Create],
    ['academic-calendar/events/:eventId/edit', AccessRight.Edit],
  ])('%s needs the Academic setup module and the %s right, and asks before typed changes are lost', async (path, right) => {
    await expectFormRoute(path, ModuleCode.AcademicSetup, right);
  });
});
