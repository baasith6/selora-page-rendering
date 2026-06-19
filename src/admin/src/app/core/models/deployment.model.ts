export enum DeploymentStatus {
  PreviewGenerating = 0,
  PreviewReady = 1,
  Approved = 2,
  Deploying = 3,
  Live = 4,
  Failed = 5,
  RolledBack = 6,
}

export interface Deployment {
  id: string;
  shopId: string;
  version: number;
  status: DeploymentStatus;
  previewUrl: string | null;
  liveUrl: string | null;
  storagePath: string | null;
  errorMessage: string | null;
  createdAt: string;
  completedAt: string | null;
}

export interface PreviewUrlResponse {
  previewUrl: string | null;
  status: DeploymentStatus | null;
}

export const DEPLOYMENT_STATUS_LABELS: Record<DeploymentStatus, string> = {
  [DeploymentStatus.PreviewGenerating]: 'Generating Preview',
  [DeploymentStatus.PreviewReady]: 'Preview Ready',
  [DeploymentStatus.Approved]: 'Approved',
  [DeploymentStatus.Deploying]: 'Publishing',
  [DeploymentStatus.Live]: 'Live',
  [DeploymentStatus.Failed]: 'Failed',
  [DeploymentStatus.RolledBack]: 'Rolled Back',
};

export const DEPLOYMENT_STATUS_SEVERITY: Record<
  DeploymentStatus,
  'secondary' | 'info' | 'success' | 'danger' | 'warn' | 'contrast'
> = {
  [DeploymentStatus.PreviewGenerating]: 'info',
  [DeploymentStatus.PreviewReady]: 'info',
  [DeploymentStatus.Approved]: 'warn',
  [DeploymentStatus.Deploying]: 'info',
  [DeploymentStatus.Live]: 'success',
  [DeploymentStatus.Failed]: 'danger',
  [DeploymentStatus.RolledBack]: 'secondary',
};
