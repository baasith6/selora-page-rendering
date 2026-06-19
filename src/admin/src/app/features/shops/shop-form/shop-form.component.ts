import { Component, inject, input, OnInit, output, signal } from '@angular/core';
import { FormArray, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { debounceTime, distinctUntilChanged, filter } from 'rxjs';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { Checkbox } from 'primeng/checkbox';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Select } from 'primeng/select';
import { Textarea } from 'primeng/textarea';
import { Toast } from 'primeng/toast';
import { defaultOpeningHours, OpeningHoursEntry } from '../../../core/models/content.model';
import { ShopDetail, ShopStatus, Theme } from '../../../core/models/shop.model';
import { ShopService, ThemeService } from '../../../core/services/shop.service';
import { PlatformSettingsService } from '../../../core/services/platform-settings.service';

@Component({
  selector: 'app-shop-form',
  imports: [ReactiveFormsModule, InputText, Textarea, Select, Button, Message, Toast, Checkbox],
  providers: [MessageService],
  templateUrl: './shop-form.component.html',
  styleUrl: './shop-form.component.scss',
})
export class ShopFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly shopService = inject(ShopService);
  private readonly themeService = inject(ThemeService);
  private readonly platformSettings = inject(PlatformSettingsService);
  private readonly messages = inject(MessageService);

  readonly shopId = input<string | null>(null);
  readonly saved = output<ShopDetail>();

  readonly themes = signal<Theme[]>([]);
  readonly platformDomain = signal('yourplatform.com');
  readonly loading = signal(false);
  readonly slugError = signal<string | null>(null);
  readonly slugValid = signal<boolean | null>(null);
  readonly isEdit = signal(false);

  readonly statusOptions = [
    { label: 'Draft', value: ShopStatus.Draft },
    { label: 'Preview Ready', value: ShopStatus.PreviewReady },
    { label: 'Live', value: ShopStatus.Live },
    { label: 'Failed', value: ShopStatus.Failed },
  ];

  readonly form = this.fb.nonNullable.group({
    shopName: ['', [Validators.required, Validators.maxLength(200)]],
    slug: ['', [Validators.required, Validators.maxLength(50)]],
    themeId: ['', Validators.required],
    phone: [''],
    whatsappNumber: [''],
    email: ['', Validators.email],
    address: [''],
    googleMapsUrl: [''],
    facebookUrl: [''],
    instagramUrl: [''],
    tikTokUrl: [''],
    description: [''],
    whatsappMessageTemplate: [''],
    status: [ShopStatus.Draft],
    openingHours: this.fb.array<ReturnType<typeof this.createHoursGroup>>([]),
  });

  get openingHours(): FormArray {
    return this.form.controls.openingHours;
  }

  private createHoursGroup(entry?: OpeningHoursEntry) {
    return this.fb.nonNullable.group({
      day: [entry?.day ?? ''],
      isOpen: [entry?.isOpen ?? true],
      open: [entry?.open ?? '09:00'],
      close: [entry?.close ?? '17:00'],
    });
  }

  private setOpeningHours(json: string | null): void {
    this.openingHours.clear();
    let entries: OpeningHoursEntry[] = defaultOpeningHours();
    if (json) {
      try {
        entries = JSON.parse(json) as OpeningHoursEntry[];
      } catch {
        entries = defaultOpeningHours();
      }
    }
    for (const entry of entries) {
      this.openingHours.push(this.createHoursGroup(entry));
    }
  }

  private serializeOpeningHours(): string {
    return JSON.stringify(this.openingHours.getRawValue());
  }

  ngOnInit(): void {
    const id = this.shopId();
    this.isEdit.set(!!id);

    this.platformSettings.getSettings().subscribe({
      next: (s) => this.platformDomain.set(s.platformDomain),
    });

    this.themeService.getThemes().subscribe({
      next: (themes) => {
        this.themes.set(themes);
        if (!id && themes.length > 0 && !this.form.controls.themeId.value) {
          this.form.patchValue({ themeId: themes[0].id });
        }
      },
      error: () => this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to load themes.' }),
    });

    if (id) {
      this.loadShop(id);
    }

    this.form.controls.slug.valueChanges
      .pipe(debounceTime(400), distinctUntilChanged(), filter((v) => !!v?.trim()))
      .subscribe((slug) => this.checkSlug(slug));

    this.form.controls.shopName.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged())
      .subscribe((name) => {
        if (!this.isEdit() && name && !this.form.controls.slug.dirty) {
          const generated = name
            .trim()
            .toLowerCase()
            .replace(/[^a-z0-9]+/g, '-')
            .replace(/-+/g, '-')
            .replace(/^-|-$/g, '');
          this.form.patchValue({ slug: generated }, { emitEvent: true });
        }
      });
  }

  private loadShop(id: string): void {
    this.loading.set(true);
    this.shopService.getShop(id).subscribe({
      next: (shop) => {
        this.form.patchValue({
          shopName: shop.shopName,
          slug: shop.slug,
          themeId: shop.themeId,
          phone: shop.phone ?? '',
          whatsappNumber: shop.whatsappNumber ?? '',
          email: shop.email ?? '',
          address: shop.address ?? '',
          googleMapsUrl: shop.googleMapsUrl ?? '',
          facebookUrl: shop.facebookUrl ?? '',
          instagramUrl: shop.instagramUrl ?? '',
          tikTokUrl: shop.tikTokUrl ?? '',
          description: shop.description ?? '',
          whatsappMessageTemplate: shop.whatsappMessageTemplate ?? '',
          status: shop.status,
        });
        this.setOpeningHours(shop.openingHoursJson);
        this.loading.set(false);
      },
      error: () => {
        this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to load shop.' });
        this.loading.set(false);
      },
    });
  }

  checkSlug(slug: string): void {
    this.shopService.validateSlug(slug, this.shopId() ?? undefined).subscribe({
      next: (result) => {
        this.slugValid.set(result.isValid);
        this.slugError.set(result.error);
        if (result.isValid && result.normalizedSlug && result.normalizedSlug !== slug) {
          this.form.patchValue({ slug: result.normalizedSlug }, { emitEvent: false });
        }
      },
    });
  }

  submit(): void {
    if (this.form.invalid || this.slugValid() === false) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    const { openingHours: _hours, ...value } = this.form.getRawValue();
    const id = this.shopId();

    const request$ = id
      ? this.shopService.updateShop(id, {
          shopName: value.shopName,
          slug: value.slug,
          themeId: value.themeId,
          logoUrl: null,
          bannerImageUrl: null,
          phone: value.phone || null,
          whatsappNumber: value.whatsappNumber || null,
          email: value.email || null,
          address: value.address || null,
          googleMapsUrl: value.googleMapsUrl || null,
          facebookUrl: value.facebookUrl || null,
          instagramUrl: value.instagramUrl || null,
          tikTokUrl: value.tikTokUrl || null,
          description: value.description || null,
          openingHoursJson: this.serializeOpeningHours(),
          whatsappMessageTemplate: value.whatsappMessageTemplate || null,
          status: value.status,
        })
      : this.shopService.createShop({
          shopName: value.shopName,
          slug: value.slug,
          themeId: value.themeId,
          phone: value.phone || null,
          whatsappNumber: value.whatsappNumber || null,
          email: value.email || null,
          address: value.address || null,
          googleMapsUrl: value.googleMapsUrl || null,
          facebookUrl: value.facebookUrl || null,
          instagramUrl: value.instagramUrl || null,
          tikTokUrl: value.tikTokUrl || null,
          description: value.description || null,
          whatsappMessageTemplate: value.whatsappMessageTemplate || null,
        });

    request$.subscribe({
      next: (shop) => {
        this.loading.set(false);
        this.messages.add({
          severity: 'success',
          summary: 'Saved',
          detail: id ? 'Shop updated.' : 'Shop created.',
        });
        this.saved.emit(shop);
      },
      error: (err) => {
        this.loading.set(false);
        const detail = err.error?.message ?? 'Failed to save shop.';
        this.messages.add({ severity: 'error', summary: 'Error', detail });
      },
    });
  }
}
