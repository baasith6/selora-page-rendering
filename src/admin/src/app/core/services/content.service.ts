import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  BlockRegistry,
  CreateProductRequest,
  CreateProductCategoryRequest,
  MediaFile,
  MediaUsageType,
  Page,
  Product,
  ProductCategory,
  ReorderPageItem,
  UpdateMediaRequest,
  UpdatePageRequest,
  UpdateProductRequest,
} from '../models/content.model';

@Injectable({ providedIn: 'root' })
export class PageService {
  private readonly http = inject(HttpClient);

  getPages(shopId: string): Observable<Page[]> {
    return this.http.get<Page[]>(`${environment.apiUrl}/shops/${shopId}/pages`);
  }

  updatePage(pageId: string, request: UpdatePageRequest): Observable<Page> {
    return this.http.put<Page>(`${environment.apiUrl}/pages/${pageId}`, request);
  }

  reorderPages(shopId: string, pages: ReorderPageItem[]): Observable<void> {
    return this.http.put<void>(`${environment.apiUrl}/shops/${shopId}/pages/reorder`, { pages });
  }

  getBlockRegistry(shopId: string): Observable<BlockRegistry> {
    return this.http.get<BlockRegistry>(`${environment.apiUrl}/shops/${shopId}/pages/block-registry`);
  }
}

@Injectable({ providedIn: 'root' })
export class ProductService {
  private readonly http = inject(HttpClient);

  getProducts(shopId: string): Observable<Product[]> {
    return this.http.get<Product[]>(`${environment.apiUrl}/shops/${shopId}/products`);
  }

  createProduct(shopId: string, request: CreateProductRequest): Observable<Product> {
    return this.http.post<Product>(`${environment.apiUrl}/shops/${shopId}/products`, request);
  }

  updateProduct(productId: string, request: UpdateProductRequest): Observable<Product> {
    return this.http.put<Product>(`${environment.apiUrl}/products/${productId}`, request);
  }

  deleteProduct(productId: string): Observable<void> {
    return this.http.delete<void>(`${environment.apiUrl}/products/${productId}`);
  }
}

@Injectable({ providedIn: 'root' })
export class ProductCategoryService {
  private readonly http = inject(HttpClient);

  getCategories(shopId: string): Observable<ProductCategory[]> {
    return this.http.get<ProductCategory[]>(`${environment.apiUrl}/shops/${shopId}/product-categories`);
  }

  createCategory(shopId: string, request: CreateProductCategoryRequest): Observable<ProductCategory> {
    return this.http.post<ProductCategory>(`${environment.apiUrl}/shops/${shopId}/product-categories`, request);
  }

  deleteCategory(categoryId: string): Observable<void> {
    return this.http.delete<void>(`${environment.apiUrl}/product-categories/${categoryId}`);
  }
}

@Injectable({ providedIn: 'root' })
export class MediaService {
  private readonly http = inject(HttpClient);

  getMedia(shopId: string, usageType?: MediaUsageType): Observable<MediaFile[]> {
    const params = usageType !== undefined ? { usageType: usageType.toString() } : undefined;
    return this.http.get<MediaFile[]>(`${environment.apiUrl}/shops/${shopId}/media`, { params });
  }

  uploadMedia(
    shopId: string,
    file: File,
    usageType: MediaUsageType = MediaUsageType.General,
    altText?: string,
  ): Observable<MediaFile> {
    const formData = new FormData();
    formData.append('file', file);
    formData.append('usageType', usageType.toString());
    if (altText) {
      formData.append('altText', altText);
    }
    return this.http.post<MediaFile>(`${environment.apiUrl}/shops/${shopId}/media/upload`, formData);
  }

  updateMedia(mediaId: string, request: UpdateMediaRequest): Observable<MediaFile> {
    return this.http.put<MediaFile>(`${environment.apiUrl}/media/${mediaId}`, request);
  }

  deleteMedia(mediaId: string): Observable<void> {
    return this.http.delete<void>(`${environment.apiUrl}/media/${mediaId}`);
  }
}
