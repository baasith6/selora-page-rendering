/**
 * Cloudflare Worker — routes live subdomains and preview paths to R2.
 *
 * Setup:
 * 1. Create R2 bucket (selora-sites) with public access via custom domain or r2.dev
 * 2. Bind bucket as R2_BUCKET in wrangler.toml
 * 3. Add wildcard DNS: *.yourplatform.com → this worker
 * 4. Route: yourplatform.com/preview/* → worker (or serve via API directly)
 *
 * R2 layout:
 *   sites/{slug}/current/index.html
 *   previews/{slug}/latest/index.html
 */

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    const host = url.hostname;
    const platformDomain = env.PLATFORM_DOMAIN || 'yourplatform.com';

    // Preview path: preview.yourplatform.com/{slug}/... or api.yourplatform.com/preview/{slug}/...
    const previewMatch = url.pathname.match(/^\/preview\/([^/]+)(\/.*)?$/);
    if (previewMatch) {
      const slug = previewMatch[1];
      const rest = previewMatch[2] || '/index.html';
      const key = `previews/${slug}/latest${rest === '/' ? '/index.html' : rest}`;
      return serveR2Object(env, key);
    }

    // Live subdomain: {slug}.yourplatform.com
    if (host.endsWith(`.${platformDomain}`) && host !== platformDomain && host !== `admin.${platformDomain}` && host !== `api.${platformDomain}`) {
      const slug = host.replace(`.${platformDomain}`, '');
      let path = url.pathname;
      if (path.endsWith('/')) path += 'index.html';
      if (path === '/') path = '/index.html';
      const key = `sites/${slug}/current${path}`;
      return serveR2Object(env, key);
    }

    return new Response('Not found', { status: 404 });
  },
};

async function serveR2Object(env, key) {
  const object = await env.R2_BUCKET.get(key);
  if (!object) {
    return new Response('Not found', { status: 404 });
  }

  const headers = new Headers();
  object.writeHttpMetadata(headers);
  headers.set('Cache-Control', 'public, max-age=3600');
  headers.set('etag', object.httpEtag);

  return new Response(object.body, { headers });
}
