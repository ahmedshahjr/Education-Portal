import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, signal } from '@angular/core';
import { FormArray, FormBuilder, FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { LatLng } from '../../core/maps/google-maps';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { phoneValidator } from '../../shared/validation/contact-validators';
import { ToastService } from '../../shared/services/toast.service';
import {
  CampusDto,
  CampusesClient,
  CampusLocationsDto,
  CampusStateDto,
  CreateCampusCommand,
  UpdateCampusCommand,
  UserDetailsClient,
  UserDetailsDto,
  UserType,
} from '../../web-api-client';
import { CampusLocationPickerComponent } from './campus-location-picker.component';
import { campusProfileOf, createCampusForm, MAX_PHONES } from './campus-form.base';
import { genderPolicyOptions } from './campus-gender-policy';

/**
 * Adds a campus (/campuses/new) or edits one (/campuses/:campusId/edit). Too many fields for a dialog, so it is a page
 * (ADR-024). The state and the city come from the school's country.
 */
@Component({
  selector: 'app-campus-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    FormPageComponent,
    FormSectionComponent,
    CampusLocationPickerComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './campus-page.component.html',
  styleUrl: './campus-page.component.css',
})
export class CampusPageComponent implements HasUnsavedChanges {
  private readonly campusesClient = inject(CampusesClient);
  private readonly userDetailsClient = inject(UserDetailsClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  /** The campus to edit, or null to add one. */
  protected readonly id = inject(ActivatedRoute).snapshot.paramMap.get('campusId');
  protected readonly heading = this.id ? $localize`:@@campuses.editHeading:Edit campus` : $localize`:@@campuses.addHeading:Add a campus`;
  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@campuses.title:Campuses`, route: '/campuses' },
    { label: this.heading },
  ];
  private readonly campus = signal<CampusDto | null>(null);
  protected readonly subtitle = computed(() => this.campus()?.name ?? $localize`:@@form.requiredHint:Fields marked * are required.`);

  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  /** The states and cities of the school's country, or null while they load. */
  protected readonly locations = signal<CampusLocationsDto | null>(null);

  /** The people who can be a campus's principal. */
  protected readonly principals = signal<readonly UserDetailsDto[]>([]);

  /** The gender policies a campus can have, with their labels. */
  protected readonly genderPolicies = genderPolicyOptions();
  protected readonly maxPhones = MAX_PHONES;

  protected readonly form = createCampusForm(this.formBuilder);

  constructor() {
    this.loadLocations();
    this.loadPrincipals();
    if (this.id) {
      this.loadCampus(this.id);
    }
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  get phones(): FormArray<FormControl<string>> {
    return this.form.controls.phones;
  }

  /** The cities of the state chosen in the form. */
  protected citiesOf(stateId: string): readonly { id: string; name: string }[] {
    const state: CampusStateDto | undefined = this.locations()?.states.find((s) => s.id === stateId);
    return state?.cities ?? [];
  }

  /** Changing the state clears the city, which must belong to the new state. */
  protected onStateChange(): void {
    this.form.controls.cityId.setValue('');
  }

  /** The place the map picker reported: the form stores it. */
  setLocation(point: LatLng): void {
    this.form.patchValue({ latitude: point.lat, longitude: point.lng });
    this.form.markAsDirty();
  }

  protected addPhone(): void {
    if (this.phones.length < MAX_PHONES) {
      this.phones.push(this.formBuilder.nonNullable.control('', [phoneValidator]));
      this.phones.markAsDirty();
      this.phones.updateValueAndValidity();
    }
  }

  protected removePhone(index: number): void {
    if (this.phones.length > 1) {
      this.phones.removeAt(index);
      this.phones.markAsDirty();
      this.phones.updateValueAndValidity();
    }
  }

  protected loadLocations(): void {
    this.campusesClient.getCampusLocations().subscribe({
      next: (locations) => this.locations.set(locations),
      error: () => this.locations.set(new CampusLocationsDto({ countryName: undefined, states: [] })),
    });
  }

  protected loadPrincipals(): void {
    this.userDetailsClient.getUserDetails(UserType.Principal).subscribe({
      next: (people) => this.principals.set(people),
      error: () => this.principals.set([]),
    });
  }

  protected back(): void {
    void this.router.navigate(['/campuses']);
  }

  protected save(): void {
    if (this.busy() || (this.id !== null && this.campus() === null) || !readyToSave(this.form, this.host)) {
      return;
    }

    const profile = campusProfileOf(this.form);
    this.busy.set(true);
    this.errors.set([]);
    const request: Observable<unknown> = this.id
      ? this.campusesClient.updateCampus(this.id, new UpdateCampusCommand(profile))
      : this.campusesClient.createCampus(new CreateCampusCommand(profile));
    request.subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success(this.id ? $localize`:@@campuses.updated:Campus saved.` : $localize`:@@campuses.added:Campus added.`);
        this.back();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }

  private loadCampus(id: string): void {
    this.campusesClient.getCampuses().subscribe({
      next: (campuses) => {
        const campus = campuses.find((item) => item.id === id);
        if (!campus) {
          this.errors.set([$localize`:@@campuses.notFound:This campus was not found. It may have been deleted.`]);
          return;
        }
        this.campus.set(campus);
        this.fill(campus);
      },
      error: (error: unknown) => this.errors.set(problemMessages(error)),
    });
  }

  private fill(campus: CampusDto): void {
    const details = campus.details;
    this.phones.clear();
    for (const number of details.phones.length > 0 ? details.phones : ['']) {
      this.phones.push(this.formBuilder.nonNullable.control(number, [phoneValidator]));
    }
    this.form.reset({
      name: campus.name,
      localName: campus.localName ?? '',
      genderPolicy: campus.genderPolicy,
      address: details.address ?? '',
      stateId: details.stateId ?? '',
      cityId: details.cityId ?? '',
      postalCode: details.postalCode ?? '',
      phones: details.phones.length > 0 ? details.phones : [''],
      website: details.website ?? '',
      schoolNumber: details.schoolNumber ?? '',
      shortName: details.shortName ?? '',
      principalId: details.principalId ?? '',
      latitude: details.latitude ?? null,
      longitude: details.longitude ?? null,
    });
  }
}
