import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Button } from 'primeng/button';
import { Card } from 'primeng/card';
import { ShopDetail } from '../../../core/models/shop.model';
import { ShopFormComponent } from '../shop-form/shop-form.component';

@Component({
  selector: 'app-shop-create',
  imports: [RouterLink, Card, Button, ShopFormComponent],
  template: `
    <div class="page-header">
      <div>
        <p-button icon="pi pi-arrow-left" [text]="true" routerLink="/shops" label="Back to Shops" />
        <h1>Create Shop</h1>
        <p>Set up a new shop website</p>
      </div>
    </div>

    <p-card>
      <app-shop-form (saved)="onSaved($event)" />
    </p-card>
  `,
  styles: `
    .page-header h1 {
      margin: 0.5rem 0 0;
    }
    .page-header p {
      margin: 0.25rem 0 0;
      color: #64748b;
    }
  `,
})
export class ShopCreateComponent {
  private readonly router = inject(Router);

  onSaved(shop: ShopDetail): void {
    this.router.navigate(['/shops', shop.id]);
  }
}
