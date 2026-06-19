import { CdkDragDrop, DragDropModule, moveItemInArray } from '@angular/cdk/drag-drop';
import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { Checkbox } from 'primeng/checkbox';
import { InputNumber } from 'primeng/inputnumber';
import { InputText } from 'primeng/inputtext';
import { Select } from 'primeng/select';
import { Textarea } from 'primeng/textarea';
import { Toast } from 'primeng/toast';
import {
  BlockRegistry,
  BlockTypeDefinition,
  ContentBlock,
  createDefaultEnvelope,
  normalizeEnvelope,
  PAGE_TYPE_LABELS,
  Page,
  PageContentEnvelope,
  PageType,
  ReorderPageItem,
} from '../../../core/models/content.model';
import { BrandingService } from '../../../core/services/branding.service';
import { MediaService, PageService } from '../../../core/services/content.service';

@Component({
  selector: 'app-page-builder',
  imports: [
    FormsModule,
    ReactiveFormsModule,
    DragDropModule,
    Button,
    Checkbox,
    InputNumber,
    InputText,
    Select,
    Textarea,
    Toast,
  ],
  providers: [MessageService],
  templateUrl: './page-builder.component.html',
  styleUrl: './page-builder.component.scss',
})
export class PageBuilderComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly pageService = inject(PageService);
  private readonly mediaService = inject(MediaService);
  private readonly brandingService = inject(BrandingService);
  private readonly messages = inject(MessageService);
  private readonly sanitizer = inject(DomSanitizer);

  readonly shopId = input.required<string>();

  readonly pages = signal<Page[]>([]);
  readonly registry = signal<BlockRegistry | null>(null);
  readonly selectedPageId = signal<string | null>(null);
  readonly selectedBlockId = signal<string | null>(null);
  readonly envelope = signal<PageContentEnvelope | null>(null);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly previewUrl = signal<SafeResourceUrl | null>(null);

  seoForm!: FormGroup;

  readonly pageTypeLabels = PAGE_TYPE_LABELS;
  readonly PageType = PageType;

  readonly selectedPage = computed(() => this.pages().find((p) => p.id === this.selectedPageId()) ?? null);

  readonly allowedBlockTypes = computed(() => {
    const page = this.selectedPage();
    const registry = this.registry();
    if (!page || !registry) return [];
    const key = PageType[page.pageType].toLowerCase();
    const types = registry.allowedByPageType[key] ?? [];
    return types.map((t) => registry.definitions[t]).filter(Boolean) as BlockTypeDefinition[];
  });

  readonly selectedBlock = computed(() => {
    const envelope = this.envelope();
    const blockId = this.selectedBlockId();
    if (!envelope || !blockId) return null;
    return envelope.blocks.find((b) => b.id === blockId) ?? null;
  });

  readonly selectedBlockFields = computed(() => {
    const block = this.selectedBlock();
    const registry = this.registry();
    if (!block || !registry) return [];
    return registry.definitions[block.type]?.fields ?? [];
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    const shopId = this.shopId();

    this.pageService.getBlockRegistry(shopId).subscribe({
      next: (registry) => this.registry.set(registry),
    });

    this.pageService.getPages(shopId).subscribe({
      next: (pages) => {
        const sorted = [...pages].sort((a, b) => a.sortOrder - b.sortOrder);
        this.pages.set(sorted);
        if (sorted.length > 0 && !this.selectedPageId()) {
          this.selectPage(sorted[0].id);
        }
        this.loading.set(false);
      },
      error: () => {
        this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to load pages.' });
        this.loading.set(false);
      },
    });
  }

  selectPage(pageId: string): void {
    const page = this.pages().find((p) => p.id === pageId);
    if (!page) return;

    this.selectedPageId.set(pageId);
    this.envelope.set(normalizeEnvelope(page.content, page.pageType));
    this.selectedBlockId.set(this.envelope()?.blocks[0]?.id ?? null);

    this.seoForm = this.fb.group({
      title: [page.title, Validators.required],
      metaTitle: [page.metaTitle ?? ''],
      metaDescription: [page.metaDescription ?? ''],
      isActive: [page.isActive],
    });
  }

  addBlock(type: string): void {
    const envelope = this.envelope();
    if (!envelope) return;

    const definition = this.registry()?.definitions[type];
    const props: Record<string, unknown> = {};
    for (const field of definition?.fields ?? []) {
      props[field.key] = this.defaultPropValue(field.fieldType);
    }

    const block: ContentBlock = {
      id: crypto.randomUUID(),
      type: type as ContentBlock['type'],
      order: envelope.blocks.length,
      props,
    };

    this.envelope.set({ ...envelope, blocks: [...envelope.blocks, block] });
    this.selectedBlockId.set(block.id);
  }

  removeBlock(blockId: string): void {
    const envelope = this.envelope();
    if (!envelope) return;
    const blocks = envelope.blocks.filter((b) => b.id !== blockId).map((b, i) => ({ ...b, order: i }));
    this.envelope.set({ ...envelope, blocks });
    if (this.selectedBlockId() === blockId) {
      this.selectedBlockId.set(blocks[0]?.id ?? null);
    }
  }

  duplicateBlock(blockId: string): void {
    const envelope = this.envelope();
    if (!envelope) return;
    const source = envelope.blocks.find((b) => b.id === blockId);
    if (!source) return;
    const copy: ContentBlock = {
      ...source,
      id: crypto.randomUUID(),
      props: { ...source.props },
      order: envelope.blocks.length,
    };
    this.envelope.set({ ...envelope, blocks: [...envelope.blocks, copy] });
    this.selectedBlockId.set(copy.id);
  }

  onBlockDrop(event: CdkDragDrop<ContentBlock[]>): void {
    const envelope = this.envelope();
    if (!envelope) return;
    const blocks = [...envelope.blocks];
    moveItemInArray(blocks, event.previousIndex, event.currentIndex);
    this.envelope.set({
      ...envelope,
      blocks: blocks.map((b, i) => ({ ...b, order: i })),
    });
  }

  updateBlockProp(key: string, value: unknown): void {
    const envelope = this.envelope();
    const blockId = this.selectedBlockId();
    if (!envelope || !blockId) return;

    const blocks = envelope.blocks.map((block) =>
      block.id === blockId ? { ...block, props: { ...block.props, [key]: value } } : block,
    );
    this.envelope.set({ ...envelope, blocks });
  }

  updateStringListItem(key: string, index: number, value: string): void {
    const block = this.selectedBlock();
    if (!block) return;
    const items = [...((block.props[key] as string[]) ?? [])];
    items[index] = value;
    this.updateBlockProp(key, items);
  }

  addStringListItem(key: string): void {
    const block = this.selectedBlock();
    if (!block) return;
    const items = [...((block.props[key] as string[]) ?? []), ''];
    this.updateBlockProp(key, items);
  }

  removeStringListItem(key: string, index: number): void {
    const block = this.selectedBlock();
    if (!block) return;
    const items = [...((block.props[key] as string[]) ?? [])];
    items.splice(index, 1);
    this.updateBlockProp(key, items);
  }

  savePage(): void {
    const page = this.selectedPage();
    const envelope = this.envelope();
    if (!page || !envelope || !this.seoForm.valid) return;

    this.saving.set(true);
    const seo = this.seoForm.getRawValue();

    this.pageService
      .updatePage(page.id, {
        title: seo.title,
        metaTitle: seo.metaTitle || null,
        metaDescription: seo.metaDescription || null,
        isActive: seo.isActive,
        content: { ...envelope, version: 2 },
      })
      .subscribe({
        next: (updated) => {
          this.pages.update((pages) => pages.map((p) => (p.id === updated.id ? updated : p)));
          this.envelope.set(normalizeEnvelope(updated.content, updated.pageType));
          this.messages.add({ severity: 'success', summary: 'Saved', detail: 'Page content saved.' });
          this.saving.set(false);
        },
        error: () => {
          this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to save page.' });
          this.saving.set(false);
        },
      });
  }

  saveNavOrder(): void {
    const items: ReorderPageItem[] = this.pages().map((p, index) => ({
      id: p.id,
      sortOrder: index,
      isActive: p.isActive,
    }));

    this.pageService.reorderPages(this.shopId(), items).subscribe({
      next: () => this.messages.add({ severity: 'success', summary: 'Saved', detail: 'Navigation order updated.' }),
      error: () => this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to reorder pages.' }),
    });
  }

  onNavDrop(event: CdkDragDrop<Page[]>): void {
    const pages = [...this.pages()];
    moveItemInArray(pages, event.previousIndex, event.currentIndex);
    this.pages.set(pages.map((p, i) => ({ ...p, sortOrder: i })));
  }

  refreshPreview(): void {
    this.brandingService.previewDraft(this.shopId()).subscribe({
      next: (result) => {
        const page = this.selectedPage();
        const file = page?.pageType === PageType.Home ? 'index.html' : `${page?.slug ?? 'index'}.html`;
        const url = `${result.previewUrl.replace(/\/$/, '')}/${file}`;
        this.previewUrl.set(this.sanitizer.bypassSecurityTrustResourceUrl(url));
      },
      error: () => this.messages.add({ severity: 'error', summary: 'Preview failed', detail: 'Could not generate preview.' }),
    });
  }

  blockLabel(type: string): string {
    return this.registry()?.definitions[type]?.label ?? type;
  }

  private defaultPropValue(fieldType: string): unknown {
    switch (fieldType) {
      case 'boolean':
        return true;
      case 'number':
        return 0;
      case 'string-list':
        return [];
      default:
        return '';
    }
  }
}
