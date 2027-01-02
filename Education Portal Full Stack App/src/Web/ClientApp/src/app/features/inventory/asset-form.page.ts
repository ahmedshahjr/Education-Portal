import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { CampusOption } from '../../shared/components/campus-filter/campus-filter.component';
import { loadCampusOptions } from '../../shared/components/campus-filter/load-campus-options';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { CampusesClient, InventoryClient, RegisterInventoryUnitCommand } from '../../web-api-client';
import { ASSET_CATEGORY_MAX_LENGTH, ASSET_NAME_MAX_LENGTH, PURCHASE_COST_MAX, requiredText, SERIAL_NUMBER_MAX_LENGTH } from './inventory.logic';

/** The warranty cannot end before the purchase: both dates are local midnight, so a plain comparison is exact. */
function warrantyNotBeforePurchase(control: AbstractControl<Date | null>): ValidationErrors | null {
  const bought = control.parent?.get('purchasedOn')?.value as Date | null | undefined;
  return bought && control.value && control.value < bought ? { warrantyBeforePurchase: true } : null;
}

/** Registers an asset on a campus (EDP-68). The limits mirror the server's. */
@Component({
  selector: 'app-asset-form-page',
  imports: [ReactiveFormsModule, FormPageComponent, FormSectionComponent, MatDatepickerModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  providers: [provideNativeDateAdapter()],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './asset-form.page.html',
})
export class AssetFormPage implements HasUnsavedChanges {
  private readonly inventory = inject(InventoryClient);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly dialogRef = inject<MatDialogRef<AssetFormPage, boolean>>(MatDialogRef, { optional: true });
  private readonly dialogData = inject<{ campusId?: string | null } | null>(MAT_DIALOG_DATA, { optional: true });
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@inventory.breadcrumb:Inventory`, route: '/inventory' },
    { label: $localize`:@@inventory.registerHeading:Register an asset` },
  ];
  protected readonly limits = { serial: SERIAL_NUMBER_MAX_LENGTH, name: ASSET_NAME_MAX_LENGTH, category: ASSET_CATEGORY_MAX_LENGTH, cost: PURCHASE_COST_MAX };
  protected readonly campuses = signal<readonly CampusOption[]>([]);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    campusId: ['', Validators.required],
    serialNumber: ['', requiredText(SERIAL_NUMBER_MAX_LENGTH)],
    name: ['', requiredText(ASSET_NAME_MAX_LENGTH)],
    category: ['', requiredText(ASSET_CATEGORY_MAX_LENGTH)],
    purchaseCost: [null as number | null, [Validators.min(0), Validators.max(PURCHASE_COST_MAX)]],
    purchasedOn: [null as Date | null],
    warrantyExpiresOn: [null as Date | null, warrantyNotBeforePurchase],
  });

  constructor() {
    const { campusId, purchasedOn, warrantyExpiresOn } = this.form.controls;
    const requested = this.dialogData?.campusId ?? inject(ActivatedRoute, { optional: true })?.snapshot.queryParamMap.get('campusId') ?? null;
    loadCampusOptions(inject(CampusesClient), this.campuses, (id) => campusId.setValue(id), requested);
    purchasedOn.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => warrantyExpiresOn.updateValueAndValidity());
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected back(saved = false): void {
    if (this.dialogRef) {
      this.dialogRef.close(saved);
      return;
    }
    void this.router.navigate(['/inventory'], { queryParams: { campusId: this.form.controls.campusId.value || null } });
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host)) {
      return;
    }
    const value = this.form.getRawValue();
    const command = new RegisterInventoryUnitCommand({
      campusId: value.campusId,
      serialNumber: value.serialNumber.trim(),
      name: value.name.trim(),
      category: value.category.trim(),
      purchaseCost: value.purchaseCost ?? undefined,
      purchasedOn: value.purchasedOn ?? undefined,
      warrantyExpiresOn: value.warrantyExpiresOn ?? undefined,
    });
    this.busy.set(true);
    this.errors.set([]);
    this.inventory.register(command).subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success($localize`:@@inventory.registered:The asset is registered.`);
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
