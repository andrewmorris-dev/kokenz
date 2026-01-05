# Kokenz SEO content pack (drafts)

This folder contains keyword-targeted landing page and resource article drafts written in Markdown, so you can publish them later as static HTML pages (ideal for SEO).

## Structure

- `landing-pages/`: high-intent pages meant to convert (download / start).
- `resources/`: helpful guides and templates meant to rank for long-tail searches.

Each Markdown file includes YAML front matter you can parse later for `title`, `description`, and `slug`.

## Recommended URL plan (when you wire this up)

- Landing pages: `/solutions/{slug}`
- Resource articles: `/resources/{slug}`

This keeps URLs clean, scalable, and easy to sitemap.

## Implementation action plan (later)

1. Add a resources index page (e.g., `Pages/Resources.razor`) and a details page (e.g., `Pages/Resource.razor` at `@page "/resources/{Slug}"`).
2. Render Markdown to HTML during SSR/prerender so crawlers see the content in the initial response (no JS dependency). Ensure the Markdown files are deployed (embed as resources or copy to the published output).
3. Parse YAML front matter per page to set `SeoHead` (`<title>`, meta description, canonical) and add `Article`/`BreadcrumbList` schema.
4. Add internal linking modules (e.g., "Related guides" + "Try Kokenz") so the hub becomes a topic cluster.
5. Update the sitemap list in `Kokenz.Web/Program.cs` to include the new URLs once they are live.

## Editorial notes

- Language assumes a US parent audience and uses "tokens" as the preferred term.
- Avoid publishing thin pages. If a page is not ready, do not include it in the sitemap (or temporarily `noindex` it).
- Before publishing, verify every product claim matches the current app (especially anything about pricing, platforms, or features marked "planned").
