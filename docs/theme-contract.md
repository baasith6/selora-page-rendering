# ShopSiteModel — Theme Contract

All Selora themes consume a single `ShopSiteModel` passed to Scriban templates. Property names in templates use **snake_case** (e.g. `shop.name`, `page.content.hero_title`).

## Root model

| Variable | Type | Description |
|----------|------|-------------|
| `shop` | ShopDetailsModel | Business info, contact, social, opening hours |
| `theme` | ThemeConfigModel | Merged theme.json + shop branding overrides |
| `branding` | BrandingSiteModel | Logo/banner placement, custom CSS, page layout picks |
| `urls` | SiteUrlsModel | Base, canonical, live, preview URLs |
| `navigation` | NavigationItemModel[] | Active pages for nav menu |
| `products` | ProductSiteModel[] | Full product catalog |
| `gallery` | GalleryImageModel[] | Gallery usage media |
| `page` | PageSiteModel | Current page being rendered |

## Shop (`shop`)

- `name`, `slug`, `description`
- `logo_url`, `banner_url`
- `phone`, `whatsapp_number`, `whatsapp_number_digits`, `email`, `address`
- `google_maps_url`, `facebook_url`, `instagram_url`, `tik_tok_url`
- `whatsapp_template`
- `opening_hours[]` — `{ day, is_open, open, close }`

## Branding (`branding`)

- `logo_placement` — `nav` | `hero` | `both`
- `banner_placement` — `hero` | `page_header` | `none`
- `custom_css` — sanitized per-shop CSS injected in `<head>`
- `page_layouts` — map of page type to layout key

## Page content (`page`)

Pages use **ContentJson v2** block envelopes:

```json
{
  "version": 2,
  "layout": "split",
  "blocks": [
    { "id": "uuid", "type": "hero", "order": 0, "props": { "title": "..." } }
  ]
}
```

Rendered in templates via:

```scriban
{{ for block in page.blocks }}
  {{ include 'blocks/' + block.type + '.html' block: block }}
{{ end }}
```

### Block types by page

| Page | Blocks |
|------|--------|
| Home | `hero`, `product_grid`, `cta`, `rich_text` |
| About | `intro`, `rich_text`, `highlights`, `image` |
| Products | `intro`, `product_grid` |
| Gallery | `intro`, `gallery_grid` |
| Contact | `intro`, `contact_info`, `map_embed`, `opening_hours` |

Legacy v1 typed content is auto-migrated to v2 on read.

## Theme structure

```text
themes/
  _shared/
    blocks/           # Shared block partials
    page-blocks.html
    head.html, nav.html, footer.html
  modern-retail/
    theme.json        # colors, fonts, layouts manifest
    home.html
    about-split.html, about-editorial.html
    contact-info-map.html, contact-centered.html
    blocks/hero.html  # Theme-specific block overrides
    assets/css/style.css
```

### Layout manifest (`theme.json`)

```json
{
  "layouts": {
    "about": [{ "key": "split", "label": "Story + Sidebar", "default": true }],
    "contact": [{ "key": "info-map", "label": "Info + Map", "default": true }]
  }
}
```

Template resolution: `about-{layout}.html`, `contact-{layout}.html` with fallback to `about.html`.

## Output files

| Page | File |
|------|------|
| Home | `index.html` |
| Others | `{slug}.html` |
| SEO | `sitemap.xml`, `robots.txt` |

Draft previews are written to `builds/_drafts/{slug}/` and served at `/preview-draft/{slug}/` with `noindex`.

## API

| Method | Route | Purpose |
|--------|-------|---------|
| GET/PUT | `/api/admin/shops/{id}/branding` | Per-shop theme overrides |
| GET | `/api/admin/themes/{id}/manifest` | Theme tokens + layout options |
| GET | `/api/admin/shops/{id}/pages/block-registry` | Block schema for page builder |
| POST | `/api/admin/shops/{id}/site/preview-draft` | Generate draft preview |
| POST | `/api/admin/shops/{id}/site/generate` | Generate full preview |
