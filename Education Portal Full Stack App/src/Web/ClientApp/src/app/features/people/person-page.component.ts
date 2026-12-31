import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../../core/auth/auth.service';
import { MODULE_CODES } from '../../core/modules/modules.service';
import { LocalDatePipe } from '../../core/i18n/local-date.pipe';
import { RightsService } from '../../core/rights/rights.service';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, map, switchMap } from 'rxjs/operators';
import { of } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { phoneValidator } from '../../shared/validation/contact-validators';
import { identityNumberValidator } from '../../shared/validation/identity-number-validators';
import { RegionalIdentityFieldsComponent } from '../../shared/components/regional-identity-fields/regional-identity-fields.component';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, CountryPacksClient, IdentityDocumentType, ModuleCode, UserDetailsClient, UserDetailsDto, UserType } from '../../web-api-client';
import { buildPersonChanges, needsAdmissionDetails } from './person-changes';
import { PersonFormData, PersonFormResult } from './person-form.models';
import { PersonFormDataService } from './person-form-data.service';
import { PersonSaverService } from './person-saver.service';

/**
 * Adds a person or changes one, on its own page (`/people/new` or `/people/:id`). Large entities get a page, not a
 * dialog (ADR-024). Adding also creates the person's login: an email and a one-time password, which the person replaces on
 * first sign-in. A parent's children, every account's roles and the campuses the person works at are chosen here too, and
 * saved with the person.
 *
 * A person's identity number can be verified (EDP-27). A verified number is read-only: only an administrator or the
 * Principal changes it, and only with a reason. The server checks every one of these rules again.
 */
@Component({
  selector: 'app-person-page',
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, FormPageComponent, FormSectionComponent, RegionalIdentityFieldsComponent, HasRightDirective, LocalDatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './person-page.component.html',
  styleUrl: './person-page.component.css',
})
export class PersonPageComponent implements HasUnsavedChanges {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly peopleClient = inject(UserDetailsClient);
  private readonly dataService = inject(PersonFormDataService);
  private readonly saver = inject(PersonSaverService);
  private readonly toast = inject(ToastService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly packs = inject(CountryPacksClient);
  private readonly auth = inject(AuthService);
  private readonly rights = inject(RightsService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  /** The person to edit, or null to add one. */
  private readonly id = this.route.snapshot.paramMap.get('id');
  protected readonly heading = this.id ? $localize`:@@people.dialogEditTitle:Edit user` : $localize`:@@people.dialogAddTitle:Add a user`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [{ label: $localize`:@@people.title:Users`, route: '/people' }, { label: this.heading }];
  protected readonly types = [UserType.Principal, UserType.Teacher, UserType.Staff, UserType.Student, UserType.Parent];
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly loadError = signal<string | null>(null);
  protected readonly errors = signal<readonly string[]>([]);

  protected data: PersonFormData | null = null;
  protected person: UserDetailsDto | null = null;
  protected adding = true;
  protected students: readonly UserDetailsDto[] = [];
  protected roles: PersonFormData['roles'] = [];
  protected campuses: PersonFormData['campuses'] = [];

  protected form = this.buildForm(null);
  protected readonly selectedType = signal<UserType>(UserType.Teacher);
  protected readonly showAdmissionNote = signal(false);
  protected readonly showChildren = signal(false);

  /** The identity documents the school's country pack asks for; empty when it asks for none (EDP-27). */
  protected readonly documents = signal<readonly IdentityDocumentType[]>([]);

  /** The rights the reveal action needs, for the template's *appHasRight (display only; the server checks again). */
  protected readonly moduleStaff = ModuleCode.Staff;
  protected readonly rightUnmask = AccessRight.Unmask;

  /** The full identity number, once the user asked to see it (EDP-27). Null while it is masked. */
  protected readonly revealedNumber = signal<string | null>(null);
  protected readonly revealing = signal(false);
  /** True once the person's identity number is verified (EDP-27). Set from the person and again after a verification. */
  protected readonly identityVerified = signal(false);

  /** The longest reason of a verified identity number's change; mirrors UpdateUserDetailsCommand on the server (EDP-27). */
  protected readonly overrideReasonMaxLength = 500;

  constructor() {
    this.packs.getCurrentSchoolCountryPack().subscribe({
      next: (pack) => this.documents.set(pack?.identityDocuments ?? []),
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });

    if (this.id === null) {
      this.start(null);
    } else {
      this.peopleClient
        .getUserDetails(undefined)
        .pipe(
          map((people) => people.find((p) => p.id === this.id) ?? null),
          switchMap((person) => (person ? this.dataService.load(person) : of(null)))
        )
        .subscribe({
          next: (data) => {
            if (data === null) {
              this.loadError.set($localize`:@@people.notFound:This user was not found.`);
              this.loading.set(false);
            } else {
              this.start(data);
            }
          },
          error: (error: unknown) => {
            this.loadError.set(problemMessages(error)[0]);
            this.loading.set(false);
          },
        });
    }
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected subtitle(): string {
    return this.person ? `${this.person.firstName} ${this.person.lastName}` : $localize`:@@form.requiredHint:Fields marked * are required.`;
  }

  protected back(): void {
    void this.router.navigate(['/people']);
  }

  /** Starts the form from the loaded data. A new person starts with an empty form and the school's choices. */
  private start(data: PersonFormData | null): void {
    const load = data ? of(data) : this.dataService.load(null);
    load.subscribe((loaded) => {
      this.data = loaded;
      this.person = loaded.person;
      this.identityVerified.set(loaded.person?.identityVerifiedAt != null);
      this.adding = loaded.person === null;
      this.students = loaded.students;
      this.roles = loaded.roles;
      this.campuses = loaded.campuses;
      this.form = this.buildForm(loaded);
      this.applyIdentityState();
      this.form.controls.identityNumber.valueChanges.subscribe(() => this.updateOverrideReason());
      this.form.controls.identityDocument.valueChanges.subscribe(() => this.updateOverrideReason());
      this.selectedType.set(this.form.controls.userType.value);
      this.showAdmissionNote.set(needsAdmissionDetails(this.selectedType()));
      this.showChildren.set(this.selectedType() === UserType.Parent);
      this.form.controls.userType.valueChanges.subscribe((type) => {
        this.selectedType.set(type);
        this.showAdmissionNote.set(needsAdmissionDetails(type));
        this.showChildren.set(type === UserType.Parent);
      });
      this.loading.set(false);
    });
  }

  private buildForm(data: PersonFormData | null) {
    const person = data?.person ?? null;
    const adding = person === null;
    const built = this.formBuilder.nonNullable.group({
      firstName: [person?.firstName ?? '', [Validators.required, Validators.maxLength(100)]],
      middleName: [person?.middleName ?? '', [Validators.maxLength(100)]],
      lastName: [person?.lastName ?? '', [Validators.required, Validators.maxLength(100)]],
      userType: [person?.userType ?? UserType.Teacher, [Validators.required]],
      phone: [person?.phone ?? '', [Validators.maxLength(30), phoneValidator]],
      identityDocument: [null as IdentityDocumentType | null],
      identityNumber: ['', [identityNumberValidator(null)]],
      email: ['', [Validators.maxLength(256)]],
      oneTimePassword: ['', [Validators.maxLength(128)]],
      identityOverrideReason: [''],
      children: [[...(data?.currentChildIds ?? [])] as string[]],
      roles: [[...(data?.currentRoleIds ?? [])] as string[]],
      campuses: [[...(data?.currentCampusIds ?? [])] as string[]],
    });

    if (adding) {
      // Adding a person creates their login, so the email and the one-time password are required.
      built.controls.email.setValidators([Validators.required, Validators.email, Validators.maxLength(256)]);
      built.controls.oneTimePassword.setValidators([Validators.required, Validators.minLength(15), Validators.maxLength(128)]);
    }
    return built;
  }

  /** Shows the full identity number, or hides it again. The server audits every reveal; the number is never logged here. */
  protected toggleIdentityNumber(): void {
    if (this.revealedNumber() !== null) {
      this.revealedNumber.set(null);
      return;
    }
    if (this.person === null || this.revealing()) {
      return;
    }

    this.revealing.set(true);
    this.peopleClient.unmaskIdentityNumber(this.person.id).subscribe({
      next: (number) => {
        this.revealedNumber.set(number);
        this.revealing.set(false);
      },
      error: (error: unknown) => {
        this.revealing.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  /** True when the signed-in account may verify this person's number: Edit in Staff, or in Students for a student (EDP-27). */
  protected canVerify(): boolean {
    if (this.adding || this.person === null || this.identityVerified() || !this.person.identityNumberMasked) {
      return false;
    }
    if (this.auth.isAdministrator()) {
      return true;
    }
    const module = this.person.userType === UserType.Student ? MODULE_CODES.students : MODULE_CODES.staff;
    return this.rights.can(module, AccessRight.Edit);
  }

  /** True when the account may change a verified number: an administrator, or the Principal (EDP-27). */
  protected canOverrideIdentity(): boolean {
    return this.auth.isAdministrator() || this.rights.isPrincipal();
  }

  /** True when the number is verified and the account may not change it: the identity fields are read-only. */
  protected identityLocked(): boolean {
    return !this.adding && this.identityVerified() && !this.canOverrideIdentity();
  }

  /** True when the number is verified and the account may change it: the reason field appears (EDP-27). */
  protected showOverrideReason(): boolean {
    return !this.adding && this.identityVerified() && this.canOverrideIdentity();
  }

  /** True when the form changes the stored number or removes it, so a verified number needs a reason. */
  private identityChanged(): boolean {
    const { identityDocument, identityNumber } = this.form.controls;
    return identityNumber.value.trim() !== '' || identityDocument.dirty;
  }

  /** Locks the identity fields when the number is verified and the account may not change it. */
  private applyIdentityState(): void {
    const { identityDocument, identityNumber } = this.form.controls;
    if (this.identityLocked()) {
      identityDocument.disable({ emitEvent: false });
      identityNumber.disable({ emitEvent: false });
    } else {
      identityDocument.enable({ emitEvent: false });
      identityNumber.enable({ emitEvent: false });
    }
    this.updateOverrideReason();
  }

  /** A verified number's change needs a reason, so the reason is required while the form changes the number. */
  private updateOverrideReason(): void {
    const reason = this.form.controls.identityOverrideReason;
    const required = this.showOverrideReason() && this.identityChanged();
    reason.setValidators(required ? [Validators.required, Validators.maxLength(this.overrideReasonMaxLength)] : [Validators.maxLength(this.overrideReasonMaxLength)]);
    reason.updateValueAndValidity({ emitEvent: false });
  }

  /** Checks a person's number now. The number is then read-only for everyone but an administrator or the Principal (EDP-27). */
  protected verify(): void {
    if (this.person === null || this.busy()) {
      return;
    }

    const person = this.person;
    this.busy.set(true);
    this.errors.set([]);
    this.peopleClient.verifyIdentityNumber(person.id).subscribe({
      next: () => {
        this.person = Object.assign(new UserDetailsDto(), person, { identityVerifiedAt: new Date() });
        this.busy.set(false);
        this.identityVerified.set(true);
        this.applyIdentityState();
        this.toast.success($localize`:@@people.verifiedDone:Identity number verified.`);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
      },
    });
  }

  protected save(): void {
    if (this.busy() || this.data === null || !readyToSave(this.form, this.host)) {
      return;
    }

    const value = this.form.getRawValue();
    // A stored document is removed only when it was emptied on purpose; an untouched one stays (its number is never shown).
    const clearIdentityDocument = !this.adding && this.form.controls.identityDocument.dirty && value.identityDocument === null;
    const result: PersonFormResult = {
      fields: buildPersonChanges({ ...value, clearIdentityDocument }, this.adding),
      childIds: value.userType === UserType.Parent ? value.children : [],
      roleIds: value.roles,
      campusIds: value.campuses,
    };

    this.busy.set(true);
    this.errors.set([]);
    this.saver.save(this.person, result, this.data).subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success(this.person ? $localize`:@@people.updated:User saved.` : $localize`:@@people.added:User added.`);
        this.back();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        // The person may have been saved before the roles, campuses or children failed; the list shows the truth.
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }
}
