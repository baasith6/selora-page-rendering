export enum PageType {
  Home = 0,
  About = 1,
  Products = 2,
  Gallery = 3,
  Contact = 4,
}

export enum MediaUsageType {
  General = 0,
  Logo = 1,
  Banner = 2,
  Product = 3,
  Gallery = 4,
}

export interface HomePageContent {
  heroTitle: string;
  heroSubtitle: string;
  heroImageUrl: string | null;
  ctaText: string;
  ctaLink: string | null;
}

export interface AboutPageContent {
  headline: string;
  storyHtml: string;
  highlights: string[];
}

export interface ProductsPageContent {
  introText: string;
}

export interface GalleryPageContent {
  introText: string;
}

export interface ContactPageContent {
  introText: string;
  showMap: boolean;
}

export const BLOCK_TYPES = {
  Hero: 'hero',
  Intro: 'intro',
  RichText: 'rich_text',
  Highlights: 'highlights',
  Cta: 'cta',
  ProductGrid: 'product_grid',
  GalleryGrid: 'gallery_grid',
  ContactInfo: 'contact_info',
  MapEmbed: 'map_embed',
  OpeningHours: 'opening_hours',
  Image: 'image',
} as const;

export type BlockType = (typeof BLOCK_TYPES)[keyof typeof BLOCK_TYPES];

export interface ContentBlock {
  id: string;
  type: BlockType;
  order: number;
  props: Record<string, unknown>;
}

export interface PageContentEnvelope {
  version: number;
  layout: string;
  blocks: ContentBlock[];
}

export type PageContent = PageContentEnvelope;

export interface Page {
  id: string;
  shopId: string;
  pageType: PageType;
  title: string;
  slug: string;
  metaTitle: string | null;
  metaDescription: string | null;
  content: PageContent;
  sortOrder: number;
  isActive: boolean;
  updatedAt: string;
}

export interface UpdatePageRequest {
  title: string;
  metaTitle?: string | null;
  metaDescription?: string | null;
  content: PageContentEnvelope;
  isActive: boolean;
}

export interface ReorderPageItem {
  id: string;
  sortOrder: number;
  isActive: boolean;
}

export interface Product {
  id: string;
  shopId: string;
  name: string;
  slug: string;
  price: number;
  description: string | null;
  category: string | null;
  productCategoryId: string | null;
  imageUrl: string | null;
  isAvailable: boolean;
  sortOrder: number;
  whatsappMessageTemplate: string | null;
  updatedAt: string;
}

export interface ProductCategory {
  id: string;
  shopId: string;
  name: string;
  slug: string;
  sortOrder: number;
}

export interface CreateProductCategoryRequest {
  name: string;
  slug?: string | null;
  sortOrder: number;
}

export interface CreateProductRequest {
  name: string;
  slug?: string | null;
  price: number;
  description?: string | null;
  category?: string | null;
  productCategoryId?: string | null;
  imageUrl?: string | null;
  isAvailable: boolean;
  sortOrder: number;
  whatsappMessageTemplate?: string | null;
}

export interface UpdateProductRequest {
  name: string;
  slug: string;
  price: number;
  description?: string | null;
  category?: string | null;
  productCategoryId?: string | null;
  imageUrl?: string | null;
  isAvailable: boolean;
  sortOrder: number;
  whatsappMessageTemplate?: string | null;
}

export interface MediaFile {
  id: string;
  shopId: string | null;
  fileName: string;
  url: string;
  thumbnailUrl: string | null;
  contentType: string;
  sizeBytes: number;
  usageType: MediaUsageType;
  altText: string | null;
  createdAt: string;
}

export interface UpdateMediaRequest {
  usageType: MediaUsageType;
  altText?: string | null;
}

export interface OpeningHoursEntry {
  day: string;
  isOpen: boolean;
  open: string | null;
  close: string | null;
}

export const PAGE_TYPE_LABELS: Record<PageType, string> = {
  [PageType.Home]: 'Home',
  [PageType.About]: 'About',
  [PageType.Products]: 'Products',
  [PageType.Gallery]: 'Gallery',
  [PageType.Contact]: 'Contact',
};

export const MEDIA_USAGE_LABELS: Record<MediaUsageType, string> = {
  [MediaUsageType.General]: 'General',
  [MediaUsageType.Logo]: 'Logo',
  [MediaUsageType.Banner]: 'Banner',
  [MediaUsageType.Product]: 'Product',
  [MediaUsageType.Gallery]: 'Gallery',
};

export const OPENING_HOURS_DAYS = [
  'Monday',
  'Tuesday',
  'Wednesday',
  'Thursday',
  'Friday',
  'Saturday',
  'Sunday',
];

export function defaultOpeningHours(): OpeningHoursEntry[] {
  return OPENING_HOURS_DAYS.map((day) => ({
    day,
    isOpen: day !== 'Saturday' && day !== 'Sunday',
    open: '09:00',
    close: '17:00',
  }));
}

export function defaultHomeContent(): HomePageContent {
  return {
    heroTitle: '',
    heroSubtitle: '',
    heroImageUrl: null,
    ctaText: 'Contact Us',
    ctaLink: null,
  };
}

export function defaultAboutContent(): AboutPageContent {
  return { headline: '', storyHtml: '', highlights: [] };
}

export function defaultProductsPageContent(): ProductsPageContent {
  return { introText: '' };
}

export function defaultGalleryContent(): GalleryPageContent {
  return { introText: '' };
}

export function defaultContactContent(): ContactPageContent {
  return { introText: '', showMap: true };
}

export interface BlockFieldDefinition {
  key: string;
  label: string;
  fieldType: string;
  required?: boolean;
}

export interface BlockTypeDefinition {
  type: string;
  label: string;
  icon: string;
  fields: BlockFieldDefinition[];
}

export interface BlockRegistry {
  definitions: Record<string, BlockTypeDefinition>;
  allowedByPageType: Record<string, string[]>;
}

export function createDefaultEnvelope(pageType: PageType): PageContentEnvelope {
  switch (pageType) {
    case PageType.Home:
      return {
        version: 2,
        layout: 'default',
        blocks: [
          {
            id: crypto.randomUUID(),
            type: BLOCK_TYPES.Hero,
            order: 0,
            props: { title: '', subtitle: '', imageUrl: null, ctaText: 'Contact Us', ctaLink: null },
          },
          {
            id: crypto.randomUUID(),
            type: BLOCK_TYPES.ProductGrid,
            order: 1,
            props: { title: '', limit: 6, showViewAll: true },
          },
        ],
      };
    case PageType.About:
      return {
        version: 2,
        layout: 'split',
        blocks: [
          { id: crypto.randomUUID(), type: BLOCK_TYPES.Intro, order: 0, props: { headline: '', text: '' } },
          { id: crypto.randomUUID(), type: BLOCK_TYPES.RichText, order: 1, props: { html: '' } },
          { id: crypto.randomUUID(), type: BLOCK_TYPES.Highlights, order: 2, props: { title: 'Why Choose Us', items: [] } },
        ],
      };
    case PageType.Products:
      return {
        version: 2,
        layout: 'default',
        blocks: [
          { id: crypto.randomUUID(), type: BLOCK_TYPES.Intro, order: 0, props: { text: '' } },
          { id: crypto.randomUUID(), type: BLOCK_TYPES.ProductGrid, order: 1, props: { title: '', limit: 0, showViewAll: false } },
        ],
      };
    case PageType.Gallery:
      return {
        version: 2,
        layout: 'default',
        blocks: [
          { id: crypto.randomUUID(), type: BLOCK_TYPES.Intro, order: 0, props: { text: '' } },
          { id: crypto.randomUUID(), type: BLOCK_TYPES.GalleryGrid, order: 1, props: { title: '' } },
        ],
      };
    case PageType.Contact:
      return {
        version: 2,
        layout: 'info-map',
        blocks: [
          { id: crypto.randomUUID(), type: BLOCK_TYPES.Intro, order: 0, props: { text: '' } },
          { id: crypto.randomUUID(), type: BLOCK_TYPES.ContactInfo, order: 1, props: { title: 'Get in Touch', showWhatsapp: true } },
          { id: crypto.randomUUID(), type: BLOCK_TYPES.OpeningHours, order: 2, props: { title: 'Opening Hours' } },
          { id: crypto.randomUUID(), type: BLOCK_TYPES.MapEmbed, order: 3, props: { showMap: true } },
        ],
      };
    default:
      return { version: 2, layout: 'default', blocks: [] };
  }
}

export function normalizeEnvelope(content: unknown, pageType: PageType): PageContentEnvelope {
  if (content && typeof content === 'object' && 'version' in content && 'blocks' in content) {
    const envelope = content as PageContentEnvelope;
    return {
      version: 2,
      layout: envelope.layout || 'default',
      blocks: [...envelope.blocks].sort((a, b) => a.order - b.order).map((b, i) => ({ ...b, order: i })),
    };
  }
  return createDefaultEnvelope(pageType);
}
