# Media Module

This module stores media in blob storage and tracks metadata in the database.
Promo site images can be seeded from disk into blob storage using the media seeder.

## Storage strategy

Media assets are stored in Azure Blob Storage using the shared `kokenz` container.
Media blobs are prefixed with `media/` to keep them organized alongside other
module content (for example, messaging bodies).

## Seed assets

Place seed images in:
- `Kokenz.Web/Modules/Media/Data/Seeds/Assets`

File rules:
- Use ASCII filenames with kebab-case (example: `home-hero.lg.jpg`).
- Keep extensions accurate (`.jpg`, `.png`, `.svg`, `.webp`).
- Optimize images before committing.
- Filenames must match the entries in `Kokenz.Web/Modules/Media/Data/Seeder.cs`.

## Media key naming

Keys identify the logical placement of an asset. Keep them stable and explicit.

Page-specific keys:
- `promo.page.{page}.{component}.{slot}.{variant}`

Shared component keys:
- `promo.shared.{component}.{slot}.{variant}`

Examples:
- `promo.page.home.hero.image.lg`
- `promo.page.pricing.plan-card.icon.md`
- `promo.shared.feature-grid.icon.sm`

Variants:
- Use size suffixes: `sm`, `md`, `lg`, `xl`.
- Optionally add density: `1x`, `2x` if needed.
- Keep the base placement the same; only the variant changes.

Resolution rule (recommended):
- Prefer `promo.page.*` when present.
- Fall back to `promo.shared.*` if no page-specific key exists.

## Seeding rules

- The seeder should read from `Data/Seeds/Assets`.
- Maintain the key -> filename list in `Kokenz.Web/Modules/Media/Data/Seeder.cs`.
- Seeding should be idempotent (re-runs should not duplicate assets).
- Never reuse a key for a different semantic placement.

## Usage rules

- UI should request assets by key.
- Use `<picture>` or `srcset` to select the appropriate variant at runtime.
- Keep key names consistent with the component/page that owns the placement.
