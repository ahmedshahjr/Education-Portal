import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';

/** What the image viewer shows: a translated title and the image's URL. */
export interface ImageViewerData {
  readonly title: string;
  readonly src: string;
}

/** Shows a school's logo or favicon at full size, in a Material dialog (the image is served as an attachment, so a link would download it). */
@Component({
  selector: 'app-image-viewer',
  imports: [MatDialogModule, MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './image-viewer.component.html',
  styleUrl: './image-viewer.component.css',
})
export class ImageViewerComponent {
  protected readonly data = inject<ImageViewerData>(MAT_DIALOG_DATA);
}
