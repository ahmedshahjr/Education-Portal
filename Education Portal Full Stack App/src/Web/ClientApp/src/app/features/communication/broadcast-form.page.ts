import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatDialogRef } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import {
  BroadcastsClient,
  CampusDto,
  CampusesClient,
  ClassLevel,
  EventAudience,
  Grade,
  SchoolRoleDto,
  SchoolRolesClient,
  SectionListItemDto,
  SectionsClient,
  SendBroadcastCommand,
} from '../../web-api-client';
import { audienceLabel, EVENT_AUDIENCES } from '../school-events/school-events.logic';
import { classLevelLabel } from '../school-page/school-page.labels';
import { BROADCAST_BODY_MAX_LENGTH, BROADCAST_TITLE_MAX_LENGTH } from './communication.logic';

/** Writes a message and sends it by email to an audience of the school, showing how many people it reaches before it is sent. */
@Component({
  selector: 'app-broadcast-form-page',
  imports: [ReactiveFormsModule, FormPageComponent, FormSectionComponent, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './broadcast-form.page.html',
})
export class BroadcastFormPage implements HasUnsavedChanges {
  private readonly broadcasts = inject(BroadcastsClient);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly dialogRef = inject<MatDialogRef<BroadcastFormPage, boolean>>(MatDialogRef, { optional: true });
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@communication.title:Communication`, route: '/communication' },
    { label: $localize`:@@communication.sendHeading:Send a message` },
  ];
  protected readonly audiences = EVENT_AUDIENCES;
  protected readonly audienceLabel = audienceLabel;
  protected readonly classLevels = Object.values(ClassLevel);
  protected readonly classLevelName = classLevelLabel;
  protected readonly titleMax = BROADCAST_TITLE_MAX_LENGTH;
  protected readonly bodyMax = BROADCAST_BODY_MAX_LENGTH;
  protected readonly campuses = signal<readonly CampusDto[]>([]);
  protected readonly roles = signal<readonly SchoolRoleDto[]>([]);
  protected readonly sections = signal<readonly SectionListItemDto[]>([]);
  /** How many accounts the chosen audience reaches; null while counting or when the count failed. */
  protected readonly recipients = signal<number | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(BROADCAST_TITLE_MAX_LENGTH)]],
    body: ['', Validators.maxLength(BROADCAST_BODY_MAX_LENGTH)],
    audience: [EventAudience.All as EventAudience, Validators.required],
    campusId: [''],
    grade: [null as ClassLevel | null],
    roleId: [''],
    sectionId: [''],
  });

  constructor() {
    // The preview is recounted for every audience and narrowing chosen. A slower earlier reply is dropped (switchMap).
    this.form.valueChanges
      .pipe(
        startWith(this.form.getRawValue()),
        map(() => this.form.getRawValue()),
        switchMap((value) =>
          this.broadcasts
            .recipientCount(value.audience, value.campusId || undefined, value.grade, value.sectionId || undefined, value.roleId || undefined)
            .pipe(catchError(() => of(null)))
        ),
        takeUntilDestroyed(),
      )
      .subscribe((count) => this.recipients.set(count));

    // A list that cannot be read leaves its field on "all", which is then what the server is asked for.
    inject(CampusesClient).getCampuses().subscribe({ next: (campuses) => this.campuses.set(campuses), error: () => this.campuses.set([]) });
    inject(SchoolRolesClient).getRoles().subscribe({ next: (roles) => this.roles.set(roles), error: () => this.roles.set([]) });
    inject(SectionsClient).getSections().subscribe({ next: (sections) => this.sections.set(sections), error: () => this.sections.set([]) });
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(saved = false): void {
    if (this.dialogRef) {
      this.dialogRef.close(saved);
      return;
    }
    void this.router.navigate(['/communication']);
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }

    const value = this.form.getRawValue();
    this.busy.set(true);
    this.errors.set([]);
    this.broadcasts
      .sendBroadcast(
        new SendBroadcastCommand({
          title: value.title.trim(),
          body: value.body.trim() || undefined,
          audience: value.audience,
          campusId: value.campusId || undefined,
          // NSwag types this property as the unrelated Grade class (a name clash); the value is a ClassLevel.
          grade: (value.grade ?? undefined) as unknown as Grade | undefined,
          roleId: value.roleId || undefined,
          sectionId: value.sectionId || undefined,
        })
      )
      .subscribe({
        next: (queued) => {
          this.form.markAsPristine();
          this.toast.success($localize`:@@communication.sent:Queued for ${queued}:count: people.`);
          this.back(true);
        },
        error: (error: unknown) => {
          this.busy.set(false);
          this.errors.set(problemMessages(error));
          this.host.scrollIntoView?.({ block: 'start' });
        },
      });
  }
}
