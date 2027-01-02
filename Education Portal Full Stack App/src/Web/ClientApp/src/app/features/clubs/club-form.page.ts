import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { CampusesClient, ClubCategory, ClubDto, ClubsClient, CreateClubCommand, StaffProfilesClient, UpdateClubCommand } from '../../web-api-client';
import {
  CLUB_CATEGORIES,
  CLUB_DESCRIPTION_MAX_LENGTH,
  CLUB_NAME_MAX_LENGTH,
  CLUB_SCHEDULE_MAX_LENGTH,
  CLUB_SEAT_CAPACITY_MAX,
  CLUB_SEAT_CAPACITY_MIN,
  clubCategoryLabel,
} from './clubs.logic';

interface AdvisorOption {
  readonly id: string;
  readonly name: string;
}

const DEFAULT_SEATS = 30;

/** Adds or edits a club (EDP-62). A club stays on its campus, so the campus is chosen only for a new one. */
@Component({
  selector: 'app-club-form-page',
  imports: [ReactiveFormsModule, FormPageComponent, FormSectionComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './club-form.page.html',
})
export class ClubFormPage implements HasUnsavedChanges {
  private readonly clubs = inject(ClubsClient);
  private readonly staffClient = inject(StaffProfilesClient);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly route = inject(ActivatedRoute, { optional: true })?.snapshot;
  private readonly dialogRef = inject<MatDialogRef<ClubFormPage, boolean>>(MatDialogRef, { optional: true });
  private readonly dialogData = inject<{ id?: string; campusId?: string | null } | null>(MAT_DIALOG_DATA, { optional: true });

  /** The club to edit, or null to add one. */
  private readonly id = this.dialogData?.id ?? this.route?.paramMap.get('id') ?? null;
  protected readonly heading = this.id ? $localize`:@@clubs.editHeading:Edit club` : $localize`:@@clubs.addHeading:Add a club`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [{ label: $localize`:@@clubs.title:Clubs and activities`, route: '/clubs' }, { label: this.heading }];
  protected readonly categories = CLUB_CATEGORIES;
  protected readonly categoryLabel = clubCategoryLabel;
  protected readonly limits = {
    name: CLUB_NAME_MAX_LENGTH,
    description: CLUB_DESCRIPTION_MAX_LENGTH,
    schedule: CLUB_SCHEDULE_MAX_LENGTH,
    seatsMin: CLUB_SEAT_CAPACITY_MIN,
    seatsMax: CLUB_SEAT_CAPACITY_MAX,
  };

  private readonly club = signal<ClubDto | null>(null);
  protected readonly campuses = signal<readonly CampusOption[]>([]);
  private readonly staff = signal<readonly AdvisorOption[]>([]);
  /** The staff of the campus. The current advisor is always listed, even when the staff list has no row for them. */
  protected readonly advisors = computed(() => {
    const { facultyAdvisorId: id, facultyAdvisorName: name } = this.club() ?? {};
    const staff = this.staff();
    return !id || staff.some((member) => member.id === id) ? staff : [{ id, name: name ?? '' }, ...staff];
  });
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(CLUB_NAME_MAX_LENGTH)]],
    campusId: ['', Validators.required],
    description: ['', Validators.maxLength(CLUB_DESCRIPTION_MAX_LENGTH)],
    category: [ClubCategory.Other as ClubCategory],
    schedule: ['', Validators.maxLength(CLUB_SCHEDULE_MAX_LENGTH)],
    facultyAdvisorId: [''],
    seatCapacity: [DEFAULT_SEATS as number | null, [Validators.required, Validators.min(CLUB_SEAT_CAPACITY_MIN), Validators.max(CLUB_SEAT_CAPACITY_MAX)]],
  });

  constructor() {
    const campuses = inject(CampusesClient);
    if (this.id) {
      this.form.controls.campusId.disable();
      loadCampusOptions(campuses, this.campuses, () => undefined);
      this.loadClub(this.id);
    } else {
      loadCampusOptions(campuses, this.campuses, (id) => this.startOnCampus(id), (this.dialogData?.campusId ?? this.route?.queryParamMap.get('campusId') ?? null));
    }
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  /** The advisor comes from the campus, so another campus empties the choice. */
  protected campusChanged(campusId: string): void {
    this.form.controls.facultyAdvisorId.setValue('');
    this.loadStaff(campusId);
  }

  protected back(saved = false): void {
    if (this.dialogRef) {
      this.dialogRef.close(saved);
      return;
    }
    void this.router.navigate(['/clubs']);
  }

  protected save(): void {
    if (this.busy() || (this.id !== null && this.club() === null) || !readyToSave(this.form, this.host)) {
      return;
    }
    this.busy.set(true);
    this.errors.set([]);
    this.request().subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success($localize`:@@clubs.saved:Club saved.`);
        this.back(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }

  private request(): Observable<unknown> {
    const value = this.form.getRawValue();
    const fields = {
      name: value.name.trim(),
      description: value.description.trim() || undefined,
      seatCapacity: value.seatCapacity!,
      category: value.category,
      schedule: value.schedule.trim() || undefined,
      facultyAdvisorId: value.facultyAdvisorId || undefined,
    };
    return this.id
      ? this.clubs.updateClub(undefined, this.id, new UpdateClubCommand(fields))
      : this.clubs.createClub(undefined, new CreateClubCommand({ campusId: value.campusId, ...fields }));
  }

  private startOnCampus(campusId: string): void {
    this.form.controls.campusId.setValue(campusId);
    this.loadStaff(campusId);
  }

  private loadClub(id: string): void {
    this.clubs.getClub(undefined, id).subscribe({
      next: ({ club }) => {
        this.club.set(club);
        this.form.reset({
          name: club.name,
          campusId: club.campusId,
          description: club.description ?? '',
          category: club.category,
          schedule: club.schedule ?? '',
          facultyAdvisorId: club.facultyAdvisorId ?? '',
          seatCapacity: club.seatCapacity,
        });
        this.loadStaff(club.campusId);
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  private loadStaff(campusId: string): void {
    this.staff.set([]);
    this.staffClient.getStaffProfiles(undefined, campusId).subscribe({
      next: (staff) => {
        // The reader may have chosen another campus meanwhile; its own answer fills the list.
        if (this.form.getRawValue().campusId === campusId) {
          this.staff.set(staff.map((member) => ({ id: member.id, name: `${member.firstName} ${member.lastName}` })));
        }
      },
      error: (error: unknown) => this.toast.error(error),
    });
  }
}
