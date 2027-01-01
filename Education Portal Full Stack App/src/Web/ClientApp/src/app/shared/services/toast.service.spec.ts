import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { describe, expect, it, vi } from 'vitest';
import { TOAST_DURATION_MS, ToastService } from './toast.service';

describe('ToastService (UI-2.7)', () => {
  function setup() {
    const snackBar = { open: vi.fn() };
    TestBed.configureTestingModule({ providers: [{ provide: MatSnackBar, useValue: snackBar }] });
    return { service: TestBed.inject(ToastService), snackBar };
  }

  it('shows a success toast for 5000 ms with Dismiss action and semantic class', () => {
    const { service, snackBar } = setup();
    service.success('Saved.');
    expect(snackBar.open).toHaveBeenCalledWith(
      'Saved.',
      'Dismiss',
      expect.objectContaining({
        duration: TOAST_DURATION_MS,
        horizontalPosition: 'end',
        verticalPosition: 'bottom',
        panelClass: ['mm-toast', 'mm-toast--success'],
      }),
    );
  });

  it('shows a message the caller already translated with error semantic class', () => {
    const { service, snackBar } = setup();
    service.error('A concession can be revoked only after its first valid day.');
    expect(snackBar.open).toHaveBeenCalledWith(
      'A concession can be revoked only after its first valid day.',
      'Dismiss',
      expect.objectContaining({
        duration: TOAST_DURATION_MS,
        panelClass: ['mm-toast', 'mm-toast--error'],
      }),
    );
  });

  it('shows the first problem message on error', () => {
    const { service, snackBar } = setup();
    service.error({ status: 403, response: '{"title":"Forbidden"}' });
    expect(snackBar.open).toHaveBeenCalledWith(
      expect.any(String),
      'Dismiss',
      expect.objectContaining({ duration: TOAST_DURATION_MS, panelClass: ['mm-toast', 'mm-toast--error'] }),
    );
    expect(snackBar.open.mock.calls[0][0]).not.toBe('');
  });

  it('supports warning and info semantic toasts', () => {
    const { service, snackBar } = setup();
    service.warning('Low balance.');
    service.info('Export started.');
    expect(snackBar.open).toHaveBeenNthCalledWith(
      1,
      'Low balance.',
      'Dismiss',
      expect.objectContaining({ panelClass: ['mm-toast', 'mm-toast--warning'] }),
    );
    expect(snackBar.open).toHaveBeenNthCalledWith(
      2,
      'Export started.',
      'Dismiss',
      expect.objectContaining({ panelClass: ['mm-toast', 'mm-toast--info'] }),
    );
  });
});
