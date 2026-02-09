# Codex Project Guide (Kokenz)

## Purpose
Ensure Codex sessions load the correct architecture context and Joplin rules
before making changes.

## Joplin access (Web Clipper API)
- Base URL: `JOPLIN_BASE_URL` (default `http://127.0.0.1:41184`)
- Token: `JOPLIN_TOKEN` or `%USERPROFILE%\.config\joplin-desktop\settings.json` (`api.token`)
- Never print the token. Never ask the user to paste it.
- Before any write: `GET /ping` must succeed; otherwise stop and report.
- PowerShell URLs: always delimit variables in query strings to avoid missing tokens.

## Required system notes (read first)
- Joplin PKM Operating Manual: `8e8660cb193f4ec0ac41d991a22fd4dc`
- Agent: Joplin Assistant (Web Clipper API): `c69ef73b6b5d48058ee523db1c845907`
- AI Agent Assistance: Roles + Guardrails: `2d4e2ba0799e4eb3a41c50b08ec25180`
- Joplin Knowledge Framework & Workflow Guide: `3dc63a2ceb0e417883ca3cbf52a043b5`
- If any note conflicts or is ambiguous: ask one direct question and stop.

## Kokenz architecture notes (Operating System/Projects/Kokenz)
- 00.5 - Architecture Guardrails (Codex): `1f6c4a536ea8435ba7b7808bf4b758d2`
- 00.6 - Architecture Guide (Render Modes + BFF + Modular Monolith):
  `d2ba83afbc2b46579eda250783f26d31`

## Development rules (TL;DR)
- Read the architecture notes before coding.
- UI calls service interfaces only; client impl calls `/api/gateway/*`.
- Gateway is the only module allowed to reference other modules.
- Gateway is exempt from the "no `Kokenz.Shared` / no `Kokenz.Web.Client`" rule (BFF coupling is allowed).
- Modules MUST NOT reference other modules or:
  - `Kokenz.Web.Client`
  - `Kokenz.Shared`
  - `Kokenz.Web` host/root files
  - Gateway
- Modules MAY reference `Platform.Core` (and `Platform.Base`) and `Kokenz.Web.Shared`.
- Cross-module work uses domain events + outbox + integration handlers only.
- Avoid JS/local storage during prerender; gate on `RendererInfo.IsInteractive`.
- Do not set a different interactive render mode on a child component.

## Execution modes + safety gates
- Default is read-only unless explicitly authorized.
- GUIDE_ONLY: read-only. No writes.
- DRAFT_ONLY: create new draft notes only when asked.
- APPLY_CHANGES: modify existing notes only after explicit authorization (e.g., "EXECUTE").
- Never delete notes or notebooks unless explicitly requested.
- No global notebook restructures unless explicitly requested.
- For bulk changes (>=5 notes or >=3 folders): propose first and wait for approval.

## When in doubt
- Read the architecture notes before implementing.
- Ask one direct question if anything is unclear.
