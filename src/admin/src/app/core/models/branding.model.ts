export enum LogoPlacement {
  Nav = 0,
  Hero = 1,
  Both = 2,
}

export enum BannerPlacement {
  Hero = 0,
  PageHeader = 1,
  None = 2,
}

export interface ThemeLayoutOption {
  key: string;
  label: string;
  default: boolean;
}

export interface ShopBranding {
  shopId: string;
  themeId: string;
  themeKey: string;
  defaultColors: Record<string, string>;
  defaultFonts: Record<string, string>;
  colors: Record<string, string>;
  fonts: Record<string, string>;
  logoPlacement: LogoPlacement;
  bannerPlacement: BannerPlacement;
  customCss: string;
  pageLayouts: Record<string, string>;
  availableLayouts: Record<string, ThemeLayoutOption[]>;
}

export interface UpdateShopBrandingRequest {
  themeId?: string | null;
  colors?: Record<string, string> | null;
  fonts?: Record<string, string> | null;
  logoPlacement: LogoPlacement;
  bannerPlacement: BannerPlacement;
  customCss?: string | null;
  pageLayouts?: Record<string, string> | null;
}

export interface ThemeManifest {
  id: string;
  themeName: string;
  themeKey: string;
  previewImageUrl: string | null;
  manifest: {
    name: string;
    key: string;
    version: string;
    colors: Record<string, string>;
    fonts: Record<string, string>;
    layouts: Record<string, ThemeLayoutOption[]>;
    previewImageUrl?: string | null;
  };
}

export interface PreviewDraftResult {
  shopId: string;
  shopSlug: string;
  previewUrl: string;
  generatedAt: string;
}

export const LOGO_PLACEMENT_OPTIONS = [
  { label: 'Navigation only', value: LogoPlacement.Nav },
  { label: 'Hero only', value: LogoPlacement.Hero },
  { label: 'Navigation & Hero', value: LogoPlacement.Both },
];

export const BANNER_PLACEMENT_OPTIONS = [
  { label: 'Hero background', value: BannerPlacement.Hero },
  { label: 'Page header', value: BannerPlacement.PageHeader },
  { label: 'Hidden', value: BannerPlacement.None },
];

export const COLOR_TOKEN_LABELS: Record<string, string> = {
  primary: 'Primary',
  secondary: 'Secondary',
  accent: 'Accent',
  background: 'Background',
  surface: 'Surface',
  text: 'Text',
  muted: 'Muted',
};

export const FONT_TOKEN_LABELS: Record<string, string> = {
  heading: 'Heading font',
  body: 'Body font',
  google_url: 'Google Fonts URL',
};
