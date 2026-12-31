import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { Observable } from 'rxjs';
import { problemMessages } from '../../core/http/problem-details';
import { RightsService } from '../../core/rights/rights.service';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { AccessRight, API_BASE_URL, ModuleCode, StaffPhotosClient, StaffProfileDto } from '../../web-api-client';
import { initials } from './staff-directory.logic';
import { staffPhotoUrl } from './staff.logic';

/** The server's limit for a staff photo. */
export const STAFF_PHOTO_MAX_BYTES = 2 * 1024 * 1024;
const PHOTO_TYPES = ['image/png', 'image/jpeg', 'image/webp'];

/** A staff member's photo, with upload and removal for people who may edit (EDP-52). The server checks the file again. */
@Component({
  selector: 'app-staff-photo',
  imports: [MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './staff-photo.component.html',
  styleUrl: './staff.css',
})
export class StaffPhotoComponent {
  readonly profile = input.required<StaffProfileDto>();
  readonly changed = output<void>();

  private readonly client = inject(StaffPhotosClient);
  private readonly rights = inject(RightsService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';

  protected readonly error = signal<string | null>(null);
  protected readonly url = computed(() => staffPhotoUrl(this.baseUrl, this.profile().id, this.profile().photoVersion));
  protected readonly name = computed(() => `${this.profile().firstName} ${this.profile().lastName}`);
  protected readonly initials = computed(() => initials(this.profile().firstName ?? '', this.profile().lastName ?? ''));
  protected readonly accept = PHOTO_TYPES.join(',');
  protected readonly canEdit = () => this.rights.can(ModuleCode.HrPayroll, AccessRight.Edit);

  protected upload(event: Event): void {
    const field = event.target as HTMLInputElement;
    const file = field.files?.[0];
    // Emptied so that choosing the same file again fires the change event.
    field.value = '';
    if (!file) {
      return;
    }
    if (!PHOTO_TYPES.includes(file.type) || file.size > STAFF_PHOTO_MAX_BYTES) {
      this.error.set($localize`:@@staff.photoRejected:Choose a PNG, JPEG or WebP image of at most 2 MB.`);
      return;
    }
    this.save(this.client.uploadStaffPhoto(this.profile().id ?? '', { data: file, fileName: file.name }));
  }

  /** Asks first, then removes the photo; the initials take its place. */
  protected confirmRemove(): void {
    this.confirmation
      .ask({
        kind: 'delete',
        title: $localize`:@@staff.photoRemoveTitle:Remove this photo?`,
        item: this.name(),
        message: $localize`:@@staff.photoRemoveMessage:The initials are shown instead until a new photo is uploaded.`,
        confirmLabel: $localize`:@@staff.photoRemove:Remove photo`,
      })
      .subscribe((confirmed) => {
        if (confirmed) {
          this.save(this.client.deleteStaffPhoto(this.profile().id ?? ''));
        }
      });
  }

  private save(request: Observable<void>): void {
    request.subscribe({
      next: () => {
        this.error.set(null);
        this.changed.emit();
      },
      error: (err: unknown) => this.error.set(problemMessages(err)[0] ?? ''),
    });
  }
}
