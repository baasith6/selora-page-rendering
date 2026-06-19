import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { Toast } from 'primeng/toast';
import {
  SHOP_STATUS_LABELS,
  SHOP_STATUS_SEVERITY,
  ShopListItem,
  ShopStatus,
} from '../../../core/models/shop.model';
import { ShopService } from '../../../core/services/shop.service';

@Component({
  selector: 'app-shop-list',
  imports: [DatePipe, RouterLink, TableModule, Button, Tag, ConfirmDialog, Toast],
  providers: [ConfirmationService, MessageService],
  templateUrl: './shop-list.component.html',
  styleUrl: './shop-list.component.scss',
})
export class ShopListComponent implements OnInit {
  private readonly shopService = inject(ShopService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly messages = inject(MessageService);
  private readonly router = inject(Router);

  readonly shops = signal<ShopListItem[]>([]);
  readonly loading = signal(true);

  readonly statusLabels = SHOP_STATUS_LABELS;
  readonly statusSeverity = SHOP_STATUS_SEVERITY;

  ngOnInit(): void {
    this.loadShops();
  }

  loadShops(): void {
    this.loading.set(true);
    this.shopService.getShops().subscribe({
      next: (shops) => {
        this.shops.set(shops);
        this.loading.set(false);
      },
      error: () => {
        this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to load shops.' });
        this.loading.set(false);
      },
    });
  }

  confirmArchive(shop: ShopListItem): void {
    this.confirmation.confirm({
      message: `Archive "${shop.shopName}"? It will be hidden from the shop list.`,
      header: 'Confirm Archive',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.shopService.archiveShop(shop.id).subscribe({
          next: () => {
            this.messages.add({ severity: 'success', summary: 'Archived', detail: 'Shop archived.' });
            this.loadShops();
          },
          error: () => {
            this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to archive shop.' });
          },
        });
      },
    });
  }

  editShop(id: string): void {
    this.router.navigate(['/shops', id]);
  }

  statusLabel(status: ShopStatus): string {
    return this.statusLabels[status];
  }

  statusSeverityFor(status: ShopStatus): 'secondary' | 'info' | 'success' | 'danger' | 'contrast' {
    return this.statusSeverity[status];
  }
}
