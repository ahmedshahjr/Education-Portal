import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { problemMessages } from '../../core/http/problem-details';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { ToastService } from '../../shared/services/toast.service';
import {
  AssignHomeroomTeacherCommand,
  CampusDto,
  CampusesClient,
  ClassOfferingDto,
  ClassOfferingsClient,
  HomeroomsClient,
  UserDetailsClient,
  UserDetailsDto,
  UserType,
} from '../../web-api-client';

/** The section letter or name the server accepts: 1 to 10 characters, the same limit the server checks. */
export const HOMEROOM_SECTION_MAX_LENGTH = 10;

/**
 * Names a teacher as the homeroom teacher of one section of a class on a campus (EDP-63). The Academic setup module and the
 * Edit right are needed; the server checks them and the campus access on every request. The form mirrors the server's
 * section limit so a wrong value is shown before anything is sent.
 */
@Component({
  selector: 'app-homerooms-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    PageHeaderComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './homerooms.page.html',
  styleUrl: './homerooms.page.css',
})
export class HomeroomsPage {
  private readonly fb = inject(FormBuilder);
  private readonly homerooms = inject(HomeroomsClient);
  private readonly campusesClient = inject(CampusesClient);
  private readonly offeringsClient = inject(ClassOfferingsClient);
  private readonly usersClient = inject(UserDetailsClient);
  private readonly toast = inject(ToastService);

  protected readonly sectionMaxLength = HOMEROOM_SECTION_MAX_LENGTH;
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly offerings = signal<readonly ClassOfferingDto[]>([]);
  protected readonly teachers = signal<readonly UserDetailsDto[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);

  protected readonly form = this.fb.nonNullable.group({
    campusId: ['', Validators.required],
    classOfferingId: ['', Validators.required],
    section: ['', [Validators.required, Validators.maxLength(HOMEROOM_SECTION_MAX_LENGTH)]],
    teacherId: ['', Validators.required],
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set(null);
    this.campusesClient.getCampuses().subscribe({
      next: (rows) => this.campuses.set(rows),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
    this.offeringsClient.getClassOfferings(undefined).subscribe({
      next: (rows) => this.offerings.set(rows),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
    this.loadTeachers();
  }

  private loadTeachers(): void {
    this.usersClient.getUserDetails(UserType.Teacher).subscribe({
      next: (rows) => this.teachers.set(rows),
      error: (error: unknown) => this.loadError.set(problemMessages(error)[0]),
    });
  }

  /** The label of a class offering in the list: its class level and academic year. */
  protected offeringLabel(offering: ClassOfferingDto): string {
    return `${offering.level} ${offering.academicYear}`;
  }

  protected assign(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.homerooms
      .assignTeacher(
        undefined,
        new AssignHomeroomTeacherCommand({
          campusId: value.campusId,
          classOfferingId: value.classOfferingId,
          section: value.section.trim(),
          teacherId: value.teacherId,
        }),
      )
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.form.patchValue({ section: '', teacherId: '' });
          this.toast.success($localize`:@@homerooms.assigned:Homeroom teacher assigned.`);
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.toast.error(problemMessages(error)[0]);
        },
      });
  }
}
