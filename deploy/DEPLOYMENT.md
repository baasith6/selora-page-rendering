# Selora Production Deployment

This guide covers deploying Selora to production with Cloudflare R2, wildcard subdomains, and a VPS.

## Architecture

```text
admin.yourplatform.com  → Cloudflare Pages (Angular admin)
api.yourplatform.com    → VPS Docker (API + PostgreSQL)
*.yourplatform.com      → Cloudflare Worker → R2 (live shop sites)
cdn.yourplatform.com    → R2 public bucket (optional custom domain)
```

## Prerequisites

- Domain on Cloudflare (free plan is sufficient)
- Cloudflare R2 bucket
- VPS with Docker (Hetzner CX22 or similar, ~$5–8/month)

## 1. Cloudflare R2

1. Create bucket `selora-sites` in Cloudflare dashboard
2. Create R2 API token with Object Read & Write
3. Optional: attach custom domain `cdn.yourplatform.com` to the bucket
4. Note: Account ID, Access Key, Secret Key

Storage layout (created automatically by the API on publish):

```text
selora-sites/
  previews/{slug}/latest/
  sites/{slug}/current/
  sites/{slug}/versions/{v}/
```

## 2. Cloudflare DNS

| Type  | Name  | Target                    |
|-------|-------|---------------------------|
| A/CNAME | api   | VPS IP or tunnel          |
| CNAME | admin | Cloudflare Pages          |
| CNAME | *     | selora-sites worker route |
| CNAME | cdn   | R2 public bucket          |

Enable **Full (strict)** SSL for all records.

## 3. Cloudflare Worker

```bash
cd deploy/cloudflare
npm install -g wrangler
wrangler login
# Edit wrangler.toml — set PLATFORM_DOMAIN and bucket name
wrangler deploy
```

Add route: `*.yourplatform.com/*` → `selora-sites` worker.

## 4. VPS Setup

```bash
# On the VPS
git clone <your-repo> selora && cd selora
cp deploy/.env.production.example .env.production
# Edit .env.production with real secrets

docker compose -f docker-compose.prod.yml --env-file .env.production up -d --build
```

Verify API health:

```bash
curl https://api.yourplatform.com/api/health
```

## 5. Admin Panel (Cloudflare Pages)

```bash
cd src/admin
pnpm install
pnpm run build --configuration=production
# Deploy dist/admin to Cloudflare Pages
# Set environment: none needed if apiUrl is '/api/admin' behind reverse proxy
# Or set production apiUrl to https://api.yourplatform.com/api/admin
```

Update [`environment.prod.ts`](../../src/admin/src/environments/environment.prod.ts) if the API URL differs.

## 6. Enable R2 in Production

R2 is enabled via environment variables in `docker-compose.prod.yml`:

```env
R2_ENABLED=true
R2_ACCOUNT_ID=...
R2_ACCESS_KEY_ID=...
R2_SECRET_ACCESS_KEY=...
R2_BUCKET_NAME=selora-sites
R2_PUBLIC_BASE_URL=https://cdn.yourplatform.com
```

[`appsettings.Production.json`](../../src/Selora.Api/appsettings.Production.json) documents all production settings.

## 7. Database Backups

Schedule daily backups on the VPS:

```bash
chmod +x deploy/scripts/backup-db.sh
crontab -e
# Add: 0 2 * * * /opt/selora/deploy/scripts/backup-db.sh
```

## 8. First Live Shop

1. Log in to admin at `https://admin.yourplatform.com`
2. Create a shop with slug `demo`
3. Select a theme, add content
4. Deploy tab → Generate Preview → Approve → Publish
5. Verify live site at `https://demo.yourplatform.com`

Run the acceptance script:

```powershell
.\deploy\scripts\acceptance-test.ps1 -ApiUrl https://api.yourplatform.com -AdminEmail admin@yourplatform.com -AdminPassword YOUR_PASSWORD
```

## Troubleshooting

| Issue | Fix |
|-------|-----|
| Theme not found on deploy | Ensure `themes/` volume is mounted in Docker |
| Preview 404 | Check `builds/` volume and `PreviewBaseUrl` config |
| Live site 404 | Verify R2 upload succeeded; check Worker route |
| CORS errors | Add admin URL to `Cors:AllowedOrigins` |
