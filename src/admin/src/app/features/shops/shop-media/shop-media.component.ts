import { DatePipe } from '@angular/common';
import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { FileUpload } from 'primeng/fileupload';
import { InputText } from 'primeng/inputtext';
import { Select } from 'primeng/select';
import { Tag } from 'primeng/tag';
import { Toast } from 'primeng/toast';
import { MEDIA_USAGE_LABELS, MediaFile, MediaUsageType } from '../../../core/models/content.model';
import { MediaService } from '../../../core/services/content.service';

@Component({
  selector: 'app-shop-media',
  imports: [
    DatePipe,
    FormsModule,
    ReactiveFormsModule,
    FileUpload,
    Button,
    Select,
    InputText,
    ConfirmDialog,
    Toast,
  ],
  providers: [ConfirmationService, MessageService],
  templateUrl: './shop-media.component.html',
  styleUrl: './shop-media.component.scss',
})
export class ShopMediaComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly mediaService = inject(MediaService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly messages = inject(MessageService);

  readonly shopId = input.required<string>();

  readonly files = signal<MediaFile[]>([]);
  readonly loading = signal(true);
  readonly uploading = signal(false);

  readonly usageLabels = MEDIA_USAGE_LABELS;
  readonly usageOptions = Object.entries(MEDIA_USAGE_LABELS).map(([value, label]) => ({
    label,
    value: Number(value) as MediaUsageType,
  }));

  readonly uploadForm = this.fb.nonNullable.group({
    usageType: [MediaUsageType.General],
    altText: [''],
  });

  ngOnInit(): void {
    this.loadMedia();
  }

  loadMedia(): void {
    this.loading.set(true);
    this.mediaService.getMedia(this.shopId()).subscribe({
      next: (files) => {
        this.files.set(files);
        this.loading.set(false);
      },
      error: () => {
        this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to load media.' });
        this.loading.set(false);
      },
    });
  }

  onUpload(event: { files: File[] }): void {
    const file = event.files[0];
    if (!file) {
      return;
    }

    const { usageType, altText } = this.uploadForm.getRawValue();
    this.uploading.set(true);

    this.mediaService.uploadMedia(this.shopId(), file, usageType, altText || undefined).subscribe({
      next: () => {
        this.uploading.set(false);
        this.messages.add({ severity: 'success', summary: 'Uploaded', detail: `${file.name} uploaded.` });
        this.uploadForm.patchValue({ altText: '' });
        this.loadMedia();
      },
      error: (err) => {
        this.uploading.set(false);
        this.messages.add({
          severity: 'error',
          summary: 'Upload failed',
          detail: err.error?.message ?? 'Failed to upload file.',
        });
      },
    });
  }

  updateUsage(file: MediaFile, usageType: MediaUsageType): void {
    this.mediaService.updateMedia(file.id, { usageType, altText: file.altText }).subscribe({
      next: (updated) => {
        this.files.update((list) => list.map((f) => (f.id === updated.id ? updated : f)));
      },
      error: () => {
        this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to update media.' });
      },
    });
  }

  updateAltText(file: MediaFile, altText: string): void {
    this.mediaService.updateMedia(file.id, { usageType: file.usageType, altText: altText || null }).subscribe({
      next: (updated) => {
        this.files.update((list) => list.map((f) => (f.id === updated.id ? updated : f)));
      },
    });
  }

  copyUrl(url: string): void {
    navigator.clipboard.writeText(url);
    this.messages.add({ severity: 'info', summary: 'Copied', detail: 'URL copied to clipboard.' });
  }

  confirmDelete(file: MediaFile): void {
    this.confirmation.confirm({
      message: `Delete "${file.fileName}"?`,
      header: 'Confirm Delete',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.mediaService.deleteMedia(file.id).subscribe({
          next: () => {
            this.messages.add({ severity: 'success', summary: 'Deleted', detail: 'File removed.' });
            this.loadMedia();
          },
          error: () => {
            this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete file.' });
          },
        });
      },
    });
  }

  formatSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  isImage(contentType: string): boolean {
    return contentType.startsWith('image/');
  }
}
