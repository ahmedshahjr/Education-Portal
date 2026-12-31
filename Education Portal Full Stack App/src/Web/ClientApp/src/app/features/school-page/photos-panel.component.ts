import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { problemMessages } from '../../core/http/problem-details';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { ConfirmDialogData } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { ConfirmationService } from '../../shared/components/confirm-dialog/confirmation.service';
import { FORM_DIALOG } from '../../shared/components/entity-form/form-dialog.component';
import { HasRightDirective } from '../../shared/directives/has-right.directive';
import { ToastService } from '../../shared/services/toast.service';
import { AccessRight, API_BASE_URL, ModuleCode, SchoolPhotoDto, SchoolPhotosClient } from '../../web-api-client';
import { PhotoFormData, PhotoFormDialog } from './photo-form.dialog';
import { photoKindLabel } from './school-page.labels';

/** The school's gallery: PNG, JPEG or WebP photos of at most 2 MB, each with a kind and a caption. */
@Component({
  selector: 'app-photos-panel',
  imports: [MatButtonModule, MatCardModule, AppIconComponent, HasRightDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './photos-panel.component.html',
  styleUrl: './school-page.css',
})
export class PhotosPanelComponent implements OnInit {
  private readonly client = inject(SchoolPhotosClient);
  private readonly toast = inject(ToastService);
  private readonly dialog = inject(MatDialog);
  private readonly confirmation = inject(ConfirmationService);
  private readonly baseUrl = inject(API_BASE_URL, { optional: true }) ?? '';

  protected readonly schoolModule = ModuleCode.School;
  protected readonly rightCreate = AccessRight.Create;
  protected readonly rightDelete = AccessRight.Delete;
  protected readonly kindLabel = photoKindLabel;

  protected readonly photos = signal<readonly SchoolPhotoDto[] | null>(null);
  protected readonly busy = signal(false);
  protected readonly errors = signal<readonly string[]>([]);

  ngOnInit(): void {
    this.load();
  }

  private load(): void {
    this.client.getSchoolPhotos(undefined).subscribe({
      next: (photos) => this.photos.set(photos),
      error: (error: unknown) => {
        this.photos.set([]);
        this.errors.set(problemMessages(error));
      },
    });
  }

  /** The address of a photo's image. The version changes when the image does, so the browser never shows an old one. */
  protected imageUrl(photo: SchoolPhotoDto): string {
    return `${this.baseUrl}/api/SchoolPhotos/${photo.id}/content?v=${encodeURIComponent(photo.version)}`;
  }

  /** Opens the form for a new photo, which goes last in the gallery. */
  protected add(): void {
    const data: PhotoFormData = { sortOrder: this.photos()?.length ?? 0 };
    this.dialog
      .open<PhotoFormDialog, PhotoFormData, boolean>(PhotoFormDialog, { ...FORM_DIALOG, data })
      .afterClosed()
      .subscribe((added) => {
        if (added) {
          this.toast.success($localize`:@@schoolPage.photoUploaded:Photo added.`);
          this.load();
        }
      });
  }

  protected confirmDelete(photo: SchoolPhotoDto): void {
    const data: ConfirmDialogData = {
      kind: 'delete',
      title: $localize`:@@schoolPage.deletePhotoTitle:Delete this photo?`,
      item: photo.caption,
      message: $localize`:@@schoolPage.deletePhotoMessage:The photo is removed from the gallery.`,
      confirmLabel: $localize`:@@schoolPage.delete:Delete`,
    };
    this.confirmation.ask(data).subscribe((confirmed) => {
      if (confirmed === true) {
        this.busy.set(true);
        this.client.deleteSchoolPhoto(undefined, photo.id).subscribe({
          next: () => {
            this.busy.set(false);
            this.toast.success($localize`:@@schoolPage.photoDeleted:Photo deleted.`);
            this.load();
          },
          error: (error: unknown) => {
            this.busy.set(false);
            this.errors.set(problemMessages(error));
          },
        });
      }
    });
  }
}
