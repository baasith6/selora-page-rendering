export enum ShopStatus {
  Draft = 0,
  PreviewReady = 1,
  Live = 2,
  Failed = 3,
  Archived = 4,
}

export interface Theme {
  id: string;
  themeName: string;
  themeKey: string;
  previewImageUrl: string | null;
  isActive: boolean;
}

export interface ShopListItem {
  id: string;
  shopName: string;
  slug: string;
  themeName: string;
  status: ShopStatus;
  updatedAt: string;
}

export interface ShopDetail {
  id: string;
  shopName: string;
  slug: string;
  themeId: string;
  themeName: string;
  logoUrl: string | null;
  bannerImageUrl: string | null;
  phone: string | null;
  whatsappNumber: string | null;
  email: string | null;
  address: string | null;
  googleMapsUrl: string | null;
  facebookUrl: string | null;
  instagramUrl: string | null;
  tikTokUrl: string | null;
  description: string | null;
  openingHoursJson: string | null;
  whatsappMessageTemplate: string | null;
  status: ShopStatus;
  createdAt: string;
  updatedAt: string;
}

export interface CreateShopRequest {
  shopName: string;
  slug?: string | null;
  themeId: string;
  phone?: string | null;
  whatsappNumber?: string | null;
  email?: string | null;
  address?: string | null;
  googleMapsUrl?: string | null;
  facebookUrl?: string | null;
  instagramUrl?: string | null;
  tikTokUrl?: string | null;
  description?: string | null;
  whatsappMessageTemplate?: string | null;
}

export interface UpdateShopRequest {
  shopName: string;
  slug: string;
  themeId: string;
  logoUrl?: string | null;
  bannerImageUrl?: string | null;
  phone?: string | null;
  whatsappNumber?: string | null;
  email?: string | null;
  address?: string | null;
  googleMapsUrl?: string | null;
  facebookUrl?: string | null;
  instagramUrl?: string | null;
  tikTokUrl?: string | null;
  description?: string | null;
  openingHoursJson?: string | null;
  whatsappMessageTemplate?: string | null;
  status: ShopStatus;
}

export interface SlugValidationResult {
  isValid: boolean;
  normalizedSlug: string | null;
  error: string | null;
}

export const SHOP_STATUS_LABELS: Record<ShopStatus, string> = {
  [ShopStatus.Draft]: 'Draft',
  [ShopStatus.PreviewReady]: 'Preview Ready',
  [ShopStatus.Live]: 'Live',
  [ShopStatus.Failed]: 'Failed',
  [ShopStatus.Archived]: 'Archived',
};

export const SHOP_STATUS_SEVERITY: Record<ShopStatus, 'secondary' | 'info' | 'success' | 'danger' | 'contrast'> = {
  [ShopStatus.Draft]: 'secondary',
  [ShopStatus.PreviewReady]: 'info',
  [ShopStatus.Live]: 'success',
  [ShopStatus.Failed]: 'danger',
  [ShopStatus.Archived]: 'contrast',
};
