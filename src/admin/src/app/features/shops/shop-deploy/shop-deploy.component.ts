import { DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, input, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { interval, switchMap, takeWhile } from 'rxjs';
import { MessageService } from 'primeng/api';
import { Button } from 'primeng/button';
import { Message } from 'primeng/message';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { Toast } from 'primeng/toast';
import {
  DEPLOYMENT_STATUS_LABELS,
  DEPLOYMENT_STATUS_SEVERITY,
  Deployment,
  DeploymentStatus,
} from '../../../core/models/deployment.model';
import { DeploymentService } from '../../../core/services/deployment.service';

@Component({
  selector: 'app-shop-deploy',
  imports: [DatePipe, TableModule, Button, Tag, Message, Toast],
  providers: [MessageService],
  templateUrl: './shop-deploy.component.html',
  styleUrl: './shop-deploy.component.scss',
})
export class ShopDeployComponent implements OnInit {
  private readonly deploymentService = inject(DeploymentService);
  private readonly messages = inject(MessageService);
  private readonly destroyRef = inject(DestroyRef);

  readonly shopId = input.required<string>();

  readonly deployments = signal<Deployment[]>([]);
  readonly loading = signal(true);
  readonly actionLoading = signal(false);
  readonly polling = signal(false);

  readonly statusLabels = DEPLOYMENT_STATUS_LABELS;
  readonly statusSeverity = DEPLOYMENT_STATUS_SEVERITY;
  readonly DeploymentStatus = DeploymentStatus;

  ngOnInit(): void {
    this.loadDeployments();
  }

  loadDeployments(): void {
    this.loading.set(true);
    this.deploymentService.getDeployments(this.shopId()).subscribe({
      next: (items) => {
        this.deployments.set(items);
        this.loading.set(false);
        this.checkPolling(items);
      },
      error: () => {
        this.messages.add({ severity: 'error', summary: 'Error', detail: 'Failed to load deployments.' });
        this.loading.set(false);
      },
    });
  }

  latest(): Deployment | null {
    return this.deployments()[0] ?? null;
  }

  generatePreview(): void {
    this.actionLoading.set(true);
    this.deploymentService.generatePreview(this.shopId()).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.messages.add({ severity: 'info', summary: 'Started', detail: 'Preview generation started.' });
        this.startPolling();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.messages.add({
          severity: 'error',
          summary: 'Error',
          detail: err.error?.message ?? 'Failed to start preview generation.',
        });
      },
    });
  }

  approve(deployment: Deployment): void {
    this.actionLoading.set(true);
    this.deploymentService.approve(this.shopId(), deployment.id).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.messages.add({ severity: 'success', summary: 'Approved', detail: 'Preview approved for publishing.' });
        this.loadDeployments();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.messages.add({
          severity: 'error',
          summary: 'Error',
          detail: err.error?.message ?? 'Failed to approve deployment.',
        });
      },
    });
  }

  publish(deployment: Deployment): void {
    this.actionLoading.set(true);
    this.deploymentService.publish(this.shopId(), deployment.id).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.messages.add({ severity: 'info', summary: 'Publishing', detail: 'Publish started.' });
        this.startPolling();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.messages.add({
          severity: 'error',
          summary: 'Error',
          detail: err.error?.message ?? 'Failed to publish.',
        });
      },
    });
  }

  rollback(deployment: Deployment): void {
    this.actionLoading.set(true);
    this.deploymentService.rollback(this.shopId(), deployment.id).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.messages.add({ severity: 'info', summary: 'Rollback', detail: `Rolling back to v${deployment.version}.` });
        this.startPolling();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.messages.add({
          severity: 'error',
          summary: 'Error',
          detail: err.error?.message ?? 'Failed to start rollback.',
        });
      },
    });
  }

  canRollback(deployment: Deployment): boolean {
    const currentLive = this.deployments().find((d) => d.status === DeploymentStatus.Live);
    return (
      (deployment.status === DeploymentStatus.Live || deployment.status === DeploymentStatus.RolledBack) &&
      currentLive?.id !== deployment.id &&
      !this.polling() &&
      !this.actionLoading()
    );
  }

  statusLabel(status: DeploymentStatus): string {
    return this.statusLabels[status];
  }

  statusSeverityFor(status: DeploymentStatus): 'secondary' | 'info' | 'success' | 'danger' | 'warn' | 'contrast' {
    return this.statusSeverity[status];
  }

  isInProgress(status: DeploymentStatus): boolean {
    return status === DeploymentStatus.PreviewGenerating || status === DeploymentStatus.Deploying;
  }

  private checkPolling(items: Deployment[]): void {
    const latest = items[0];
    if (latest && this.isInProgress(latest.status) && !this.polling()) {
      this.startPolling();
    }
  }

  private startPolling(): void {
    if (this.polling()) {
      return;
    }

    this.polling.set(true);
    interval(2000)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        switchMap(() => this.deploymentService.getDeployments(this.shopId())),
        takeWhile((items) => {
          const latest = items[0];
          const inProgress = latest ? this.isInProgress(latest.status) : false;
          this.deployments.set(items);
          if (!inProgress) {
            this.polling.set(false);
            if (latest?.status === DeploymentStatus.PreviewReady) {
              this.messages.add({ severity: 'success', summary: 'Ready', detail: 'Preview is ready.' });
            } else if (latest?.status === DeploymentStatus.Live) {
              this.messages.add({ severity: 'success', summary: 'Live', detail: 'Site is now live.' });
            } else if (latest?.status === DeploymentStatus.Failed) {
              this.messages.add({
                severity: 'error',
                summary: 'Failed',
                detail: latest.errorMessage ?? 'Deployment failed.',
              });
            }
          }
          return inProgress;
        }, true),
      )
      .subscribe();
  }
}
