import { NEVER } from 'rxjs';
import { vi } from 'vitest';

/** The reference a form dialog gets when a spec draws it without opening it: no click outside, no key, and a `close` to check. */
export const dialogRefStub = () => ({ close: vi.fn(), backdropClick: () => NEVER, keydownEvents: () => NEVER });
