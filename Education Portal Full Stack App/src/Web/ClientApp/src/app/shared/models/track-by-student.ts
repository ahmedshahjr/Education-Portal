import { TrackByFunction } from '@angular/core';

/**
 * Keeps a mat-table row (and the input the user is typing in) when its object is replaced by a changed copy of the same
 * student's row.
 */
export const trackByStudent: TrackByFunction<{ readonly studentId: string }> = (_, row) => row.studentId;
