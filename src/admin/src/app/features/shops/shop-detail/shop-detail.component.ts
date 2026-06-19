import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Button } from 'primeng/button';
import { Tabs, TabList, Tab, TabPanels, TabPanel } from 'primeng/tabs';
import { Tag } from 'primeng/tag';
import {
  SHOP_STATUS_LABELS,
  SHOP_STATUS_SEVERITY,
  ShopDetail,
  ShopStatus,
} from '../../../core/models/shop.model';
import { ShopService } from '../../../core/services/shop.service';
import { PlatformSettingsService } from '../../../core/services/platform-settings.service';
import { ShopFormComponent } from '../shop-form/shop-form.component';
import { PageBuilderComponent } from '../page-builder/page-builder.component';
import { ShopCustomizeComponent } from '../shop-customize/shop-customize.component';
import { ShopProductsComponent } from '../shop-products/shop-products.component';
import { ShopMediaComponent } from '../shop-media/shop-media.component';
import { ShopDeployComponent } from '../shop-deploy/shop-deploy.component';

@Component({
  selector: 'app-shop-detail',
  imports: [
    RouterLink,
    Button,
    Tabs,
    TabList,
    Tab,
    TabPanels,
    TabPanel,
    Tag,
    ShopFormComponent,
    PageBuilderComponent,
    ShopCustomizeComponent,
    ShopProductsComponent,
    ShopMediaComponent,
    ShopDeployComponent,
  ],
  templateUrl: './shop-detail.component.html',
  styleUrl: './shop-detail.component.scss',
})
export class ShopDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly shopService = inject(ShopService);
  private readonly platformSettings = inject(PlatformSettingsService);

  readonly shopId = signal(this.route.snapshot.paramMap.get('id') ?? '');
  readonly shop = signal<ShopDetail | null>(null);
  readonly platformDomain = signal('yourplatform.com');

  readonly statusLabels = SHOP_STATUS_LABELS;
  readonly statusSeverity = SHOP_STATUS_SEVERITY;

  ngOnInit(): void {
    this.platformSettings.getSettings().subscribe({
      next: (s) => this.platformDomain.set(s.platformDomain),
    });

    const id = this.shopId();
    if (id) {
      this.shopService.getShop(id).subscribe({
        next: (shop) => this.shop.set(shop),
      });
    }
  }

  onSaved(updated: ShopDetail): void {
    this.shop.set(updated);
  }

  statusLabel(status: ShopStatus): string {
    return this.statusLabels[status];
  }

  statusSeverityFor(status: ShopStatus): 'secondary' | 'info' | 'success' | 'danger' | 'contrast' {
    return this.statusSeverity[status];
  }
}
