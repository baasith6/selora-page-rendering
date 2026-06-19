import { CurrencyPipe } from '@angular/common';
import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { Dialog } from 'primeng/dialog';
import { InputNumber } from 'primeng/inputnumber';
import { InputText } from 'primeng/inputtext';
import { Select } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { Textarea } from 'primeng/textarea';
import { Toast } from 'primeng/toast';
import { ToggleSwitch } from 'primeng/toggleswitch';
import { Product } from '../../../core/models/content.model';
import { MediaService, ProductCategoryService, ProductService } from '../../../core/services/content.service';

@Component({
  selector: 'app-shop-products',
  imports: [
    CurrencyPipe,
    ReactiveFormsModule,
    TableModule,
    Button,
    Dialog,
    InputText,
    InputNumber,
    Textarea,
    ToggleSwitch,
    Select,
    Tag,
    ConfirmDialog,
    Toast,
  ],
  providers: [ConfirmationService, MessageService],
  templateUrl: './shop-products.component.html',
  styleUrl: './shop-products.component.scss',
})
export class ShopProductsComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly productService = inject(ProductService);
  private readonly categoryService = inject(ProductCategoryService);
  private readonly mediaService = inject(MediaService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly messages = inject(MessageService);

  readonly shopId = input.required<string>();

  readonly products = signal<Product[]>([]);
  readonly categories = signal<{ label: string; value: string | null }[]>([]);
  readonly loading = signal(true);
  readonly dialogVisible = signal(false);
  readonly categoryDialogVisible = signal(false);
  readonly saving = signal(false);
  readonly categorySaving = signal(false);
  readonly editingProduct = signal<Product | null>(null);
  readonly imageOptions = signal<{ label: string; value: string }[]>([]);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    slug: [''],
    price: [0, [Validators.required, Validators.min(0)]],
    description: [''],
    category: [''],
    productCategoryId: [null as string | null],
    imageUrl: [''],
    isAvailable: [true],
    sortOrder: [0],
    whatsappMessageTemplate: [''],
  });

  readonly categoryForm = this.fb.nonNullable.group({
    name: ['', Validators.required],
  });

  ngOnInit(): void {
    this.loadProducts();
    this.loadImages();
    this.loadCategories();
  }

  loadCategories(): void {
    this.categoryService.getCategories(this.shopId()).subscribe({
      next: (items) => {
        this.categories.set([
          { label: 'None', value: null },
          ...items.map((c) => ({ label: c.name, value: c.id })),
        ]);
      },
    });
  }

  loadProducts(): void {
    this.loading.set(true);
    this.productService.getProducts(this.shopId()).subscribe({
      next: (products) => {
        this.products.set(products);
        this.loading.set(false);
      },
      error: () => {
        this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to load products.' });
        this.loading.set(false);
      },
    });
  }

  loadImages(): void {
    this.mediaService.getMedia(this.shopId()).subscribe({
      next: (files) => {
        this.imageOptions.set([
          { label: 'None', value: '' },
          ...files.map((f) => ({ label: f.fileName, value: f.url })),
        ]);
      },
    });
  }

  openCategoryDialog(): void {
    this.categoryForm.reset({ name: '' });
    this.categoryDialogVisible.set(true);
  }

  saveCategory(): void {
    if (this.categoryForm.invalid) {
      this.categoryForm.markAllAsTouched();
      return;
    }

    this.categorySaving.set(true);
    this.categoryService
      .createCategory(this.shopId(), {
        name: this.categoryForm.getRawValue().name,
        sortOrder: Math.max(0, this.categories().length - 1),
      })
      .subscribe({
        next: () => {
          this.categorySaving.set(false);
          this.categoryDialogVisible.set(false);
          this.messages.add({ severity: 'success', summary: 'Saved', detail: 'Category created.' });
          this.loadCategories();
        },
        error: (err) => {
          this.categorySaving.set(false);
          this.messages.add({
            severity: 'error',
            summary: 'Error',
            detail: err.error?.message ?? 'Failed to create category.',
          });
        },
      });
  }

  openCreate(): void {
    this.editingProduct.set(null);
    this.form.reset({
      name: '',
      slug: '',
      price: 0,
      description: '',
      category: '',
      productCategoryId: null,
      imageUrl: '',
      isAvailable: true,
      sortOrder: this.products().length,
      whatsappMessageTemplate: '',
    });
    this.dialogVisible.set(true);
  }

  openEdit(product: Product): void {
    this.editingProduct.set(product);
    this.form.patchValue({
      name: product.name,
      slug: product.slug,
      price: product.price,
      description: product.description ?? '',
      category: product.category ?? '',
      productCategoryId: product.productCategoryId,
      imageUrl: product.imageUrl ?? '',
      isAvailable: product.isAvailable,
      sortOrder: product.sortOrder,
      whatsappMessageTemplate: product.whatsappMessageTemplate ?? '',
    });
    this.dialogVisible.set(true);
  }

  saveProduct(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    const value = this.form.getRawValue();
    const editing = this.editingProduct();

    const request = {
      name: value.name,
      slug: value.slug || null,
      price: value.price,
      description: value.description || null,
      category: value.category || null,
      productCategoryId: value.productCategoryId || null,
      imageUrl: value.imageUrl || null,
      isAvailable: value.isAvailable,
      sortOrder: value.sortOrder,
      whatsappMessageTemplate: value.whatsappMessageTemplate || null,
    };

    const op$ = editing
      ? this.productService.updateProduct(editing.id, { ...request, slug: value.slug || editing.slug })
      : this.productService.createProduct(this.shopId(), request);

    op$.subscribe({
      next: () => {
        this.saving.set(false);
        this.dialogVisible.set(false);
        this.messages.add({
          severity: 'success',
          summary: 'Saved',
          detail: editing ? 'Product updated.' : 'Product created.',
        });
        this.loadProducts();
      },
      error: (err) => {
        this.saving.set(false);
        this.messages.add({
          severity: 'error',
          summary: 'Error',
          detail: err.error?.message ?? 'Failed to save product.',
        });
      },
    });
  }

  confirmDelete(product: Product): void {
    this.confirmation.confirm({
      message: `Delete "${product.name}"?`,
      header: 'Confirm Delete',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.productService.deleteProduct(product.id).subscribe({
          next: () => {
            this.messages.add({ severity: 'success', summary: 'Deleted', detail: 'Product removed.' });
            this.loadProducts();
          },
          error: () => {
            this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to delete product.' });
          },
        });
      },
    });
  }
}
