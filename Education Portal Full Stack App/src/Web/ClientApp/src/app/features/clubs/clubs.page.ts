import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { Observable } from 'rxjs';
import { CalendarDatePipe } from '../../core/i18n/calendar-date.pipe';
import { problemMessages } from '../../core/http/problem-details';
import { CampusFilterComponent, CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AchievementCategory,
  AddClubMemberCommand,
  CampusDto,
  CampusesClient,
  ClubCategory,
  ClubDetailDto,
  ClubsClient,
  CreateClubCommand,
  IClubDto,
  RecordStudentAchievementCommand,
  SetClubStatusCommand,
  StaffProfileListItemDto,
  StaffProfilesClient,
  StudentAchievementsClient,
  StudentDirectoryItemDto,
  StudentsClient,
  UpdateClubCommand,
} from '../../web-api-client';
import {
  ACHIEVEMENT_CATEGORIES,
  ACHIEVEMENT_REMARKS_MAX_LENGTH,
  ACHIEVEMENT_TITLE_MAX_LENGTH,
  achievementCategoryLabel,
  CLUB_CATEGORIES,
  CLUB_DESCRIPTION_MAX_LENGTH,
  CLUB_NAME_MAX_LENGTH,
  CLUB_SCHEDULE_MAX_LENGTH,
  CLUB_SEAT_CAPACITY_MAX,
  CLUB_SEAT_CAPACITY_MIN,
  clubCategoryLabel,
} from './clubs.logic';

/** A club as the table shows it, with its campus name for the list. */
interface ClubRow extends IClubDto {
  readonly campusName: string;
}

/** The status filter of the list: every club, only active clubs, or only inactive clubs. */
type StatusFilter = 'all' | 'active' | 'inactive';

/**
 * The clubs of the school (Academic setup module, EDP-62): the list with campus, category and status filters, a form to add or
 * edit a club, activation and deactivation, and for the selected club its roster and the achievements logged against it. The
 * server decides what the user may see and change; the form mirrors the server's limits so a wrong value is shown before anything
 * is sent.
 */
@Component({
  selector: 'app-clubs-page',
  imports: [
    MatTableModule,
    CalendarDatePipe,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    PageHeaderComponent,
    EmptyStateComponent,
    CampusFilterComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [provideNativeDateAdapter()],
  templateUrl: './clubs.page.html',
  styleUrl: './clubs.page.css',
})
export class ClubsPage {
  private readonly clubsClient = inject(ClubsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly staffClient = inject(StaffProfilesClient);
  private readonly studentsClient = inject(StudentsClient);
  private readonly achievementsClient = inject(StudentAchievementsClient);
  private readonly toast = inject(ToastService);

  protected readonly achievementCategories = ACHIEVEMENT_CATEGORIES;
  protected readonly achievementLabel = achievementCategoryLabel;
  protected readonly clubCategories = CLUB_CATEGORIES;
  protected readonly categoryLabel = clubCategoryLabel;
  protected readonly limits = {
    name: CLUB_NAME_MAX_LENGTH,
    description: CLUB_DESCRIPTION_MAX_LENGTH,
    schedule: CLUB_SCHEDULE_MAX_LENGTH,
    seatCapacityMin: CLUB_SEAT_CAPACITY_MIN,
    seatCapacityMax: CLUB_SEAT_CAPACITY_MAX,
    title: ACHIEVEMENT_TITLE_MAX_LENGTH,
    remarks: ACHIEVEMENT_REMARKS_MAX_LENGTH,
  };

  protected readonly clubs = signal<readonly ClubRow[] | null>(null);
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly staff = signal<readonly StaffProfileListItemDto[]>([]);
  protected readonly students = signal<readonly StudentDirectoryItemDto[]>([]);
  protected readonly loadError = signal<string | null>(null);

  /** The filters of the list: campus (null for all), category (null for all) and status. */
  protected readonly selectedCampusId = signal<string | null>(null);
  protected readonly selectedCategory = signal<ClubCategory | null>(null);
  protected readonly selectedStatus = signal<StatusFilter>('all');

  /** The club whose roster is open, and its detail. */
  protected readonly selectedId = signal<string | null>(null);
  protected readonly detail = signal<ClubDetailDto | null>(null);

  /** The form is open for a new club (editingId null) or for the club being edited. */
  protected readonly adding = signal(false);
  protected readonly editingId = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly campusOptions = computed<readonly CampusOption[]>(() =>
    this.campuses().map((campus) => ({ id: campus.id, name: campus.name })),
  );

  protected readonly visibleRows = computed(() => {
    const campusId = this.selectedCampusId();
    const category = this.selectedCategory();
    const status = this.selectedStatus();
    return (this.clubs() ?? []).filter(
      (club) =>
        (campusId === null || club.campusId === campusId) &&
        (category === null || club.category === category) &&
        (status === 'all' || club.isActive === (status === 'active')),
    );
  });

  protected readonly form = inject(FormBuilder).group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(CLUB_NAME_MAX_LENGTH)]],
    campusId: [null as string | null, Validators.required],
    description: ['', Validators.maxLength(CLUB_DESCRIPTION_MAX_LENGTH)],
    category: [ClubCategory.Other as ClubCategory, Validators.required],
    schedule: ['', Validators.maxLength(CLUB_SCHEDULE_MAX_LENGTH)],
    facultyAdvisorId: [null as string | null],
    seatCapacity: [30 as number | null, [Validators.required, Validators.min(CLUB_SEAT_CAPACITY_MIN), Validators.max(CLUB_SEAT_CAPACITY_MAX)]],
  });

  protected readonly memberForm = inject(FormBuilder).group({
    studentId: [null as string | null, Validators.required],
  });

  protected readonly achievementForm = inject(FormBuilder).group({
    studentId: [null as string | null, Validators.required],
    category: [AchievementCategory.Academic as AchievementCategory, Validators.required],
    title: ['', [Validators.required, Validators.maxLength(ACHIEVEMENT_TITLE_MAX_LENGTH)]],
    achievedOn: [null as Date | null, Validators.required],
    remarks: ['', Validators.maxLength(ACHIEVEMENT_REMARKS_MAX_LENGTH)],
  });

  constructor() {
    this.load();
    this.form.controls.campusId.valueChanges.pipe(takeUntilDestroyed()).subscribe((campusId) => this.loadStaff(campusId));
  }

  protected load(): void {
    this.loadError.set(null);
    this.clubs.set(null);
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => {
        this.campuses.set(campuses);
        this.loadClubs(campuses);
      },
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  private loadClubs(campuses: readonly CampusDto[]): void {
    const names = new Map(campuses.map((campus) => [campus.id, campus.name]));
    this.clubsClient.getClubs(undefined, undefined, undefined, undefined).subscribe({
      next: (clubs) => this.clubs.set(clubs.map((club) => ({ ...club, campusName: names.get(club.campusId) ?? '' }))),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** The staff of a campus, to pick a faculty advisor from. Nothing is loaded until a campus is chosen. */
  private loadStaff(campusId: string | null): void {
    if (campusId === null) {
      this.staff.set([]);
      return;
    }
    this.staffClient.getStaffProfiles(undefined, campusId).subscribe({
      next: (staff) => this.staff.set(staff),
      error: () => this.staff.set([]),
    });
  }

  /** Opens a club's roster and achievements, and loads the students of its campus to pick from. */
  protected select(club: IClubDto): void {
    this.selectedId.set(club.id);
    this.detail.set(null);
    this.clubsClient.getClub(undefined, club.id).subscribe({
      next: (detail) => this.detail.set(detail),
      error: (error: unknown) => this.toast.error(problemMessages(error)[0]),
    });
    this.studentsClient.getDirectory(undefined, club.campusId, undefined, undefined, undefined, undefined, undefined).subscribe((students) => this.students.set(students));
  }

  protected startAdd(): void {
    this.errors.set([]);
    this.editingId.set(null);
    this.form.controls.campusId.enable();
    this.form.reset({
      name: '',
      campusId: this.selectedCampusId(),
      description: '',
      category: ClubCategory.Other,
      schedule: '',
      facultyAdvisorId: null,
      seatCapacity: 30,
    });
    this.adding.set(true);
  }

  /** Opens the form with a club's details. The campus stays fixed, because a club belongs to one campus. */
  protected startEdit(club: ClubRow): void {
    this.errors.set([]);
    this.editingId.set(club.id);
    this.form.controls.campusId.disable();
    this.form.reset({
      name: club.name,
      campusId: club.campusId,
      description: club.description ?? '',
      category: club.category,
      schedule: club.schedule ?? '',
      facultyAdvisorId: club.facultyAdvisorId ?? null,
      seatCapacity: club.seatCapacity,
    });
    this.loadStaff(club.campusId);
    this.adding.set(true);
  }

  protected cancelAdd(): void {
    this.adding.set(false);
    this.editingId.set(null);
    this.form.controls.campusId.enable();
    this.errors.set([]);
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const id = this.editingId();
    const request: Observable<unknown> =
      id === null
        ? this.clubsClient.createClub(
            undefined,
            new CreateClubCommand({
              campusId: value.campusId!,
              name: value.name.trim(),
              description: value.description.trim() || undefined,
              seatCapacity: value.seatCapacity!,
              category: value.category,
              schedule: value.schedule.trim() || undefined,
              facultyAdvisorId: value.facultyAdvisorId ?? undefined,
            }),
          )
        : this.clubsClient.updateClub(
            undefined,
            id,
            new UpdateClubCommand({
              name: value.name.trim(),
              description: value.description.trim() || undefined,
              seatCapacity: value.seatCapacity!,
              category: value.category,
              schedule: value.schedule.trim() || undefined,
              facultyAdvisorId: value.facultyAdvisorId ?? undefined,
            }),
          );
    this.busy.set(true);
    request.subscribe({
      next: () => {
        this.busy.set(false);
        this.cancelAdd();
        this.toast.success($localize`:@@clubs.saved:Club saved.`);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  /** Makes a club active or inactive. An inactive club takes no new members and is never deleted. */
  protected toggleStatus(club: ClubRow): void {
    this.clubsClient.setStatus(undefined, club.id, new SetClubStatusCommand({ isActive: !club.isActive })).subscribe({
      next: () => {
        this.toast.success($localize`:@@clubs.statusSaved:Club status saved.`);
        this.load();
      },
      error: (error: unknown) => this.toast.error(problemMessages(error)[0]),
    });
  }

  protected addMember(): void {
    const club = this.detail();
    if (club === null || this.memberForm.invalid) {
      this.memberForm.markAllAsTouched();
      return;
    }
    const command = new AddClubMemberCommand({ studentId: this.memberForm.controls.studentId.value! });
    this.clubsClient.addMember(undefined, club.club.id, command).subscribe({
      next: () => {
        this.memberForm.reset({ studentId: null });
        this.refreshDetail();
      },
      error: (error: unknown) => this.toast.error(problemMessages(error)[0]),
    });
  }

  protected removeMember(studentId: string): void {
    const club = this.detail();
    if (club === null) {
      return;
    }
    this.clubsClient.removeMember(undefined, club.club.id, studentId).subscribe({
      next: () => this.refreshDetail(),
      error: (error: unknown) => this.toast.error(problemMessages(error)[0]),
    });
  }

  protected logAchievement(): void {
    const club = this.detail();
    if (club === null || this.achievementForm.invalid) {
      this.achievementForm.markAllAsTouched();
      return;
    }
    const value = this.achievementForm.getRawValue();
    const command = new RecordStudentAchievementCommand({
      studentId: value.studentId!,
      campusId: club.club.campusId,
      clubId: club.club.id,
      category: value.category,
      title: value.title.trim(),
      achievedOn: value.achievedOn!,
      remarks: value.remarks.trim() || undefined,
    });
    this.achievementsClient.recordAchievement(undefined, command).subscribe({
      next: () => {
        this.achievementForm.reset({ studentId: null, category: AchievementCategory.Academic, title: '', achievedOn: null, remarks: '' });
        this.refreshDetail();
      },
      error: (error: unknown) => this.toast.error(problemMessages(error)[0]),
    });
  }

  private refreshDetail(): void {
    const id = this.selectedId();
    if (id !== null) {
      this.clubsClient.getClub(undefined, id).subscribe((detail) => this.detail.set(detail));
    }
  }
}
