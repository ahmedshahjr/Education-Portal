import { computed, Directive, ElementRef, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, CampusesClient, ModuleCode, SchoolCalendarClient, SchoolCalendarDto } from '../../web-api-client';
import { deleteEntryQuestion } from './academic-calendar.labels';
import { dateKey, fromDateKey, monthRange } from './academic-calendar.logic';
import { SchoolCalendarApi } from './school-calendar.api';

/**
 * What the holiday page and the event page share: they open from a day of the calendar, read their entry from its month,
 * save, delete after a question, and go back to the day. The address names the day, because the API reads the calendar by
 * month and has no read of one entry.
 */
@Directive()
export abstract class CalendarEntryFormBase<TEntry extends { id: string; title: string }> implements HasUnsavedChanges {
  protected readonly client = inject(SchoolCalendarClient);
  protected readonly formBuilder = inject(FormBuilder);
  private readonly api = inject(SchoolCalendarApi);
  private readonly rights = inject(RightsService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly route = inject(ActivatedRoute).snapshot;

  /** The entry to edit, or null to add one. */
  protected readonly id = this.route.paramMap.get('entryId');
  /** The day and the campus filter of the calendar the page was opened from. */
  protected readonly day = fromDateKey(this.route.queryParamMap.get('day')) ?? new Date();
  protected readonly campusFilter = this.route.queryParamMap.get('campusId');

  protected readonly campuses = signal<readonly CampusOption[]>([]);
  protected readonly entry = signal<TEntry | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);
  protected readonly canDelete = computed(() => this.entry() !== null && this.rights.can(ModuleCode.AcademicSetup, AccessRight.Delete));

  protected abstract readonly form: AbstractControl;
  protected abstract readonly kind: Parameters<typeof deleteEntryQuestion>[0];

  /** The entries of this kind in a month. */
  protected abstract entriesOf(month: SchoolCalendarDto): readonly TEntry[];
  /** Fills the form with the saved entry. */
  protected abstract show(entry: TEntry): void;
  protected abstract deleteRequest(id: string): Observable<unknown>;

  constructor() {
    // Without the campus list the entry can still be for the whole school, as on the calendar.
    inject(CampusesClient)
      .getCampuses()
      .subscribe({
        next: (campuses) => this.campuses.set(campuses.map((campus) => ({ id: campus.id, name: campus.name }))),
        error: () => this.campuses.set([]),
      });
    if (this.id) {
      this.load(this.id);
    }
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  /** Back to the calendar, on the day of the entry. */
  protected back(day: Date = this.day): void {
    void this.router.navigate(['/academic-calendar'], { queryParams: { day: dateKey(day), campusId: this.campusFilter } });
  }

  /** True when the form is valid, nothing is being sent, and an entry to edit has been read. */
  protected ready(): boolean {
    return !this.busy() && (this.id === null || this.entry() !== null) && readyToSave(this.form, this.host);
  }

  protected confirmDelete(entry: TEntry): void {
    this.confirmation.ask(deleteEntryQuestion(this.kind, entry.title)).subscribe((confirmed) => {
      if (confirmed) {
        this.send(this.deleteRequest(entry.id), $localize`:@@academicCalendar.entryDeleted:Removed from the calendar.`, this.day);
      }
    });
  }

  /** Sends a save or a delete, then goes back to `day`. A refusal is shown and keeps what was typed. */
  protected send(request: Observable<unknown>, done: string, day: Date): void {
    this.busy.set(true);
    this.errors.set([]);
    request.subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success(done);
        this.back(day);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }

  private load(id: string): void {
    const { from, to } = monthRange(this.day);
    this.api.read(from, to, this.campusFilter, false).subscribe({
      next: (month) => {
        const entry = this.entriesOf(month).find((item) => item.id === id);
        if (!entry) {
          this.errors.set([$localize`:@@academicCalendar.entryNotFound:This entry was not found. It may have been removed or moved to another month.`]);
          return;
        }
        this.entry.set(entry);
        this.show(entry);
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }
}
