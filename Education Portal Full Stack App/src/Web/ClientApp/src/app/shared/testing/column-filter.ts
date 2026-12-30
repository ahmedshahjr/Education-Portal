import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { ComponentFixture } from '@angular/core/testing';
import { MatSelectHarness } from '@angular/material/select/testing';

/** The filter dropdown on the header of a table column, found by the column's name as a screen reader hears it. */
export async function columnFilter(fixture: ComponentFixture<unknown>, header: string): Promise<MatSelectHarness> {
  const label = `Filter by ${header}`;
  const found: string[] = [];
  for (const select of await TestbedHarnessEnvironment.loader(fixture).getAllHarnesses(MatSelectHarness.with({ selector: '.mm-table-filter' }))) {
    const name = (await (await select.host()).getAttribute('aria-label')) ?? '';
    if (name === label) {
      return select;
    }
    found.push(name);
  }
  throw new Error(`No column filter "${label}". Found: ${found.join(', ') || 'none'}`);
}

/** The choices a column's filter offers. */
export async function columnFilterChoices(fixture: ComponentFixture<unknown>, header: string): Promise<string[]> {
  const select = await columnFilter(fixture, header);
  await select.open();
  const choices = await Promise.all((await select.getOptions()).map((option) => option.getText()));
  await select.close();
  return choices;
}

/** Ticks exactly these values in a column's filter, as a user does, and closes it. No value lets every row through. */
export async function filterColumn(fixture: ComponentFixture<unknown>, header: string, ...values: string[]): Promise<void> {
  const select = await columnFilter(fixture, header);
  await select.open();
  for (const option of await select.getOptions()) {
    if ((await option.isSelected()) !== values.includes(await option.getText())) {
      await option.click();
    }
  }
  await select.close();
}
