import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { MODULE_CODES } from '../../../core/modules/modules.service';
import { RightsService } from '../../../core/rights/rights.service';
import { BadgeTone, StatusBadgeComponent } from '../../../shared/components/status-badge/status-badge.component';
import { AccessRight, AdmissionEnquiryDto, AdmissionsClient, EnquiryStatus } from '../../../web-api-client';

/** Recent admission enquiries widget on the school dashboard (UI-3.2). Shown only when the user holds Admissions View right. */
@Component({
  selector: 'app-recent-admissions-card',
  imports: [MatCardModule, RouterLink, StatusBadgeComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './recent-admissions-card.component.html',
  styleUrl: './recent-admissions-card.component.scss',
})
export class RecentAdmissionsCardComponent {
  private readonly admissions = inject(AdmissionsClient);
  private readonly rights = inject(RightsService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly canView = computed(() => this.rights.can(MODULE_CODES.admissions, AccessRight.View));
  protected readonly items = signal<readonly AdmissionEnquiryDto[] | null>(null);
  protected readonly visible = computed(() => this.canView() && (this.items()?.length ?? 0) > 0);

  constructor() {
    if (!this.canView()) {
      return;
    }
    this.admissions
      .getEnquiries(undefined, undefined, undefined, undefined, undefined, undefined, undefined, undefined)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => this.items.set(list.slice(0, 5)),
        error: () => this.items.set([]),
      });
  }

  protected statusTone(status: EnquiryStatus): BadgeTone {
    switch (status) {
      case EnquiryStatus.Enrolled:
        return 'success';
      case EnquiryStatus.Rejected:
      case EnquiryStatus.Closed:
        return 'neutral';
      default:
        return 'info';
    }
  }
}
