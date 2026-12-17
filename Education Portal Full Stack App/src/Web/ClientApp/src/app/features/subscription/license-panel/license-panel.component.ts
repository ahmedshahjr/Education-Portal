import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { problemMessages } from '../../../core/http/problem-details';
import { LocalDatePipe } from '../../../core/i18n/local-date.pipe';
import { ToastService } from '../../../shared/services/toast.service';
import { LicenseStatus, LicenseStatusDto, LicensingClient, UploadLicenseLeaseCommand } from '../../../web-api-client';

/** The longest compact lease the server accepts (LicenseLeaseVerifier.MaxCompactLength). Mirrored here so a wrong size is shown before any request. */
export const LICENSE_LEASE_MAX_LENGTH = 16 * 1024;

/**
 * The offline licence of the school (EDP-21): its status, the lease in force, and a form to upload a renewed signed lease.
 * Only the school administrator can upload; the server checks that again. A restricted school can still upload here.
 */
@Component({
  selector: 'app-license-panel',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, LocalDatePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './license-panel.component.html',
  styleUrl: './license-panel.component.scss',
})
export class LicensePanelComponent implements OnInit {
  private readonly licensing = inject(LicensingClient);
  private readonly formBuilder = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  protected readonly status = signal<LicenseStatusDto | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  /** The status of the school as text, translated here, never shown as the raw enum name. */
  protected readonly statusText = computed(() => {
    switch (this.status()?.status) {
      case LicenseStatus.NotRequired:
        return $localize`:@@licence.statusNotRequired:Cloud school: no licence lease needed`;
      case LicenseStatus.Active:
        return $localize`:@@licence.statusActive:Active`;
      case LicenseStatus.ExpiringSoon:
        return $localize`:@@licence.statusExpiringSoon:Active, expiring soon`;
      case LicenseStatus.Missing:
        return $localize`:@@licence.statusMissing:Read-only: no lease uploaded`;
      case LicenseStatus.Expired:
        return $localize`:@@licence.statusExpired:Read-only: the lease has expired`;
      case LicenseStatus.ClockRollback:
        return $localize`:@@licence.statusClockRollback:Read-only: the device clock was moved back`;
      default:
        return '';
    }
  });

  protected readonly form = this.formBuilder.nonNullable.group({
    lease: ['', [Validators.required, Validators.maxLength(LICENSE_LEASE_MAX_LENGTH)]],
  });

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.licensing.getStatus(undefined).subscribe({
      next: (status) => this.status.set(status),
      error: () => this.status.set(null),
    });
  }

  protected upload(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.busy.set(true);
    this.errors.set([]);
    this.licensing.uploadLease(new UploadLicenseLeaseCommand({ lease: this.form.getRawValue().lease.trim() })).subscribe({
      next: () => {
        this.busy.set(false);
        this.form.reset();
        this.toast.success($localize`:@@licence.uploaded:The licence lease was uploaded.`);
        this.load();
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.errors.set(problemMessages(error));
        this.toast.error(error);
      },
    });
  }
}
