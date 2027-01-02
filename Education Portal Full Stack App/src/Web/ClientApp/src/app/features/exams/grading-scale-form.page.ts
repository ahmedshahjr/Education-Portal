import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import { FormArray, FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatDialogRef } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { problemMessages } from '../../core/http/problem-details';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { readyToSave } from '../../shared/components/entity-form/form-checks';
import { FormPageComponent } from '../../shared/components/entity-form/form-page.component';
import { FormSectionComponent } from '../../shared/components/entity-form/form-section.component';
import { HasUnsavedChanges } from '../../shared/components/entity-form/unsaved-changes.guard';
import { BreadcrumbItem } from '../../shared/models/navigation.models';
import { ToastService } from '../../shared/services/toast.service';
import { CreateGradingScaleCommand, GradeBandDto, GradingScalesClient, IGradeBandDto } from '../../web-api-client';
import { bandsOverlap } from './exams.logic';

export const SCALE_NAME_MAX_LENGTH = 100;

/**
 * Adds a grading scale. It has any number of bands, so it is a page and not a dialog (ADR-024). The server checks that the
 * bands cover 0 to 100 without gaps or overlaps; the form only catches the plain mistakes first.
 */
@Component({
  selector: 'app-grading-scale-form-page',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, AppIconComponent, FormPageComponent, FormSectionComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './grading-scale-form.page.html',
  styleUrl: '../academics/academics.css',
})
export class GradingScaleFormPage implements HasUnsavedChanges {
  private readonly client = inject(GradingScalesClient);
  private readonly router = inject(Router);
  private readonly dialogRef = inject<MatDialogRef<GradingScaleFormPage, boolean>>(MatDialogRef, { optional: true });
  private readonly toast = inject(ToastService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly breadcrumbs: readonly BreadcrumbItem[] = [
    { label: $localize`:@@exams.title:Exams`, route: '/exams' },
    { label: $localize`:@@exams.addScaleHeading:Add a grading scale` },
  ];
  protected readonly nameMax = SCALE_NAME_MAX_LENGTH;
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  protected readonly form = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(SCALE_NAME_MAX_LENGTH)]],
    bands: this.formBuilder.array([this.newBand()]),
  });

  protected get bands(): FormArray {
    return this.form.controls.bands;
  }

  /** True when the bands typed so far have a band that ends before it starts, or two bands that share percent. */
  protected get bandsProblem(): boolean {
    const bands = this.bands.getRawValue() as IGradeBandDto[];
    return bands.some((band) => band.minPercent > band.maxPercent) || bandsOverlap(bands);
  }

  hasUnsavedChanges(): boolean {
    return this.form.dirty;
  }

  protected removeBandAria(index: number): string {
    return $localize`:@@exams.removeBand:Remove band ${index + 1}:number:`;
  }

  protected addBand(): void {
    this.bands.push(this.newBand());
    this.form.markAsDirty();
  }

  protected removeBand(index: number): void {
    if (this.bands.length > 1) {
      this.bands.removeAt(index);
      this.form.markAsDirty();
    }
  }

  protected back(saved = false): void {
    if (this.dialogRef) {
      this.dialogRef.close(saved);
      return;
    }
    void this.router.navigate(['/exams'], { queryParams: { tab: 'scales' } });
  }

  protected save(): void {
    if (this.busy() || !readyToSave(this.form, this.host) || this.bandsProblem) {
      return;
    }
    const value = this.form.getRawValue();
    const command = new CreateGradingScaleCommand({
      name: value.name.trim(),
      bands: (value.bands as IGradeBandDto[]).map((band) => new GradeBandDto({ ...band, letter: band.letter.trim() })),
    });
    this.busy.set(true);
    this.errors.set([]);
    this.client.createGradingScale(command).subscribe({
      next: () => {
        this.form.markAsPristine();
        this.toast.success($localize`:@@exams.scaleSaved:Grading scale saved.`);
        this.back(true);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.host.scrollIntoView?.({ block: 'start' });
      },
    });
  }

  private newBand() {
    return this.formBuilder.nonNullable.group({
      minPercent: [0, [Validators.required, Validators.min(0), Validators.max(100)]],
      maxPercent: [100, [Validators.required, Validators.min(0), Validators.max(100)]],
      letter: ['', [Validators.required, Validators.maxLength(5)]],
      points: new FormControl<number | null>(null, [Validators.min(0)]),
    });
  }
}
