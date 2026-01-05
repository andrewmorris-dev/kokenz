---
title: "SEO content publishing plan (Markdown -> SEO pages)"
audience: "Kokenz maintainers"
---

# SEO content publishing plan (Markdown -> SEO pages)

Goal: publish the Markdown drafts in `Kokenz.Web.Client/Content/seo/` as crawlable, fast, SSR-rendered HTML pages with correct titles, meta descriptions, canonicals, and (optionally) structured data.

Why: a new domain typically wins early on long-tail queries. A small topic cluster (landing pages + practical guides) gives you relevance and internal linking without needing backlinks on day one.

## Option A (fastest): convert Markdown into Razor pages

Best when you only want to ship 5-15 pages quickly.

Steps:

1. Create `Pages/Resources/*.razor` and `Pages/Solutions/*.razor`.
2. Paste the content into each page as HTML/Razor markup.
3. Add `SeoHead` per page (title/description/canonical).
4. Add links back to `/how-it-works`, `/features`, and `/download`.
5. Add the new URLs to the sitemap.

Pros:
- minimal moving parts
- no new dependencies

Cons:
- authoring is harder (not Markdown)
- scaling to 50+ pages gets painful

## Option B (recommended): render Markdown at runtime (scales cleanly)

Best when you want a real content hub that can grow.

High-level approach:

- Keep Markdown as the source-of-truth.
- Add a small Markdown renderer (server-side) so the initial HTML response contains the full content.
- Parse YAML front matter for SEO fields (title/description/slug).

Suggested routes:

- `/solutions/{slug}` -> landing pages from `landing-pages/`
- `/resources/{slug}` -> articles from `resources/`
- `/resources` and `/solutions` -> index pages

Implementation steps:

1. Add a content index (at startup):
   - enumerate `Kokenz.Web.Client/Content/seo/landing-pages/*.md` and `.../resources/*.md`
   - ensure the Markdown files are available at runtime (embed as resources or copy to the published output)
   - parse YAML front matter (title/description/slug)
   - keep in memory for fast lookup by slug
2. Add Markdown rendering:
   - render Markdown to HTML during SSR/prerender
   - keep the HTML stable (no client-only content for core copy)
3. Add pages:
   - `/resources` list page (title, description, excerpt)
   - `/resources/{slug}` details page
   - `/solutions` list page
   - `/solutions/{slug}` details page
4. Add SEO per page:
   - `SeoHead` using front matter values
   - canonical URL
   - OpenGraph/Twitter images (once you have a real OG image)
   - optional JSON-LD `Article` for resources and `SoftwareApplication` references where relevant
5. Add internal linking:
   - "Related guides" module (manual list at first)
   - CTA module to `/download` and `/how-it-works`
6. Add sitemap support:
   - include only pages you want indexed
   - avoid publishing thin drafts; keep them out of the sitemap until ready

## Editorial rules (non-negotiable for SEO + trust)

- Do not publish pages with claims you cannot verify (downloads, ratings, reviews, platform availability).
- Avoid kid-directed commercialization language. Keep copy parent-first.
- Prefer plain search terms in headings (chores, rewards, chore chart app) and use "tokens" as the brand term inside the copy.

## Rollout plan

1. Ship 3 landing pages + 2 resources first (quality over volume).
2. Add internal links between them (a true mini-cluster).
3. Once indexed, publish the rest and add a simple "Resources" link in the footer.
4. Submit sitemap in Search Console and monitor indexing/queries.
