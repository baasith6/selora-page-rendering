import { Component, inject, input, OnInit, signal } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { ColorPicker } from 'primeng/colorpicker';
import { Select } from 'primeng/select';
import { SelectButton } from 'primeng/selectbutton';
import { Textarea } from 'primeng/textarea';
import { Toast } from 'primeng/toast';
import {
  BANNER_PLACEMENT_OPTIONS,
  COLOR_TOKEN_LABELS,
  FONT_TOKEN_LABELS,
  LOGO_PLACEMENT_OPTIONS,
  ShopBranding,
  ThemeLayoutOption,
  UpdateShopBrandingRequest,
} from '../../../core/models/branding.model';
import { BrandingService } from '../../../core/services/branding.service';
import { ThemeService } from '../../../core/services/shop.service';
import { Theme } from '../../../core/models/shop.model';
import { PAGE_TYPE_LABELS, PageType } from '../../../core/models/content.model';
import { environment } from '../../../../environments/environment';

@Component({
  selector: 'app-shop-customize',
  imports: [FormsModule, ReactiveFormsModule, Button, ColorPicker, Select, SelectButton, Textarea, Toast],
  providers: [MessageService],
  templateUrl: './shop-customize.component.html',
  styleUrl: './shop-customize.component.scss',
})
export class ShopCustomizeComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly brandingService = inject(BrandingService);
  private readonly themeService = inject(ThemeService);
  private readonly messages = inject(MessageService);
  private readonly sanitizer = inject(DomSanitizer);

  readonly shopId = input.required<string>();

  readonly branding = signal<ShopBranding | null>(null);
  readonly themes = signal<Theme[]>([]);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly previewUrl = signal<SafeResourceUrl | null>(null);
  readonly previewPage = signal('index.html');

  form!: FormGroup;
  colorTokens: string[] = [];
  fontTokens: string[] = [];
  layoutPageTypes: { key: string; label: string; options: ThemeLayoutOption[] }[] = [];

  readonly logoOptions = LOGO_PLACEMENT_OPTIONS;
  readonly bannerOptions = BANNER_PLACEMENT_OPTIONS;
  readonly colorLabels = COLOR_TOKEN_LABELS;
  readonly fontLabels = FONT_TOKEN_LABELS;
  readonly previewPages = [
    { label: 'Home', value: 'index.html' },
    { label: 'About', value: 'about.html' },
    { label: 'Products', value: 'products.html' },
    { label: 'Gallery', value: 'gallery.html' },
    { label: 'Contact', value: 'contact.html' },
  ];

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.themeService.getThemes().subscribe({
      next: (themes) => this.themes.set(themes),
    });

    this.brandingService.getBranding(this.shopId()).subscribe({
      next: (branding) => {
        this.branding.set(branding);
        this.buildForm(branding);
        this.loading.set(false);
      },
      error: () => {
        this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to load branding.' });
        this.loading.set(false);
      },
    });
  }

  buildForm(branding: ShopBranding): void {
    this.colorTokens = Object.keys(branding.defaultColors);
    this.fontTokens = Object.keys(branding.defaultFonts).filter((k) => k !== 'google_url');
    this.layoutPageTypes = Object.entries(branding.availableLayouts)
      .filter(([key]) => key === 'about' || key === 'contact')
      .map(([key, options]) => ({
        key,
        label: PAGE_TYPE_LABELS[this.pageTypeFromKey(key)],
        options,
      }));

    this.form = this.fb.group({
      themeId: [branding.themeId],
      logoPlacement: [branding.logoPlacement],
      bannerPlacement: [branding.bannerPlacement],
      customCss: [branding.customCss],
      colors: this.fb.group(
        Object.fromEntries(this.colorTokens.map((token) => [token, [branding.colors[token] ?? branding.defaultColors[token] ?? '']])),
      ),
      fonts: this.fb.group(
        Object.fromEntries(
          [...this.fontTokens, 'google_url'].map((token) => [token, [branding.fonts[token] ?? branding.defaultFonts[token] ?? '']]),
        ),
      ),
      pageLayouts: this.fb.group(
        Object.fromEntries(
          this.layoutPageTypes.map(({ key }) => [key, [branding.pageLayouts[key] ?? '']]),
        ),
      ),
    });
  }

  save(refreshPreview = true): void {
    if (!this.form) return;
    this.saving.set(true);
    const value = this.form.getRawValue();
    const request: UpdateShopBrandingRequest = {
      themeId: value.themeId,
      logoPlacement: value.logoPlacement,
      bannerPlacement: value.bannerPlacement,
      customCss: value.customCss,
      colors: value.colors,
      fonts: value.fonts,
      pageLayouts: value.pageLayouts,
    };

    this.brandingService.updateBranding(this.shopId(), request).subscribe({
      next: (branding) => {
        this.branding.set(branding);
        this.messages.add({ severity: 'success', summary: 'Saved', detail: 'Branding updated.' });
        this.saving.set(false);
        if (refreshPreview) {
          this.refreshPreview();
        }
      },
      error: (err) => {
        this.messages.add({
          severity: 'error',
          summary: 'Error',
          detail: err.error?.message ?? 'Failed to save branding.',
        });
        this.saving.set(false);
      },
    });
  }

  refreshPreview(): void {
    this.brandingService.previewDraft(this.shopId()).subscribe({
      next: (result) => {
        const base = result.previewUrl.replace(/\/$/, '');
        const url = `${base}/${this.previewPage()}`;
        this.previewUrl.set(this.sanitizer.bypassSecurityTrustResourceUrl(url));
      },
      error: () => {
        this.messages.add({ severity: 'error', summary: 'Preview failed', detail: 'Could not generate draft preview.' });
      },
    });
  }

  onPreviewPageChange(page: string): void {
    this.previewPage.set(page);
    const current = this.previewUrl();
    if (current) {
      const raw = (current as unknown as { changingThisBreaksApplicationSecurity?: string }).changingThisBreaksApplicationSecurity ?? '';
      const base = raw.replace(/\/[^/]+\.html$/, '').replace(/\/$/, '');
      this.previewUrl.set(this.sanitizer.bypassSecurityTrustResourceUrl(`${base}/${page}`));
    } else {
      this.refreshPreview();
    }
  }

  resetColor(token: string): void {
    const branding = this.branding();
    if (!branding) return;
    this.form.get(['colors', token])?.setValue(branding.defaultColors[token] ?? '');
  }

  themePreviewUrl(theme: Theme): string {
    return `${environment.apiUrl.replace('/api/admin', '')}${theme.previewImageUrl ?? ''}`;
  }

  private pageTypeFromKey(key: string): PageType {
    return key === 'about' ? PageType.About : PageType.Contact;
  }
}
