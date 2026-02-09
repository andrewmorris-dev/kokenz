# Messaging Module

This module provides an opinionated, provider-agnostic messaging pipeline for Kokenz.
The current scope is email delivery via Postmark, with the architecture designed to
support additional mediums (SMS, push) and provider failover later.

## Goals and non-goals

Goals:
- Use the existing outbox/eventing system for reliable, async delivery.
- Keep templates inside Kokenz so provider changes do not require template duplication.
- Store full message bodies outside the database to avoid growth and improve auditability.
- Keep the implementation simple and aligned with the current Blazor/.NET stack.

Non-goals (for now):
- No MVC rendering pipeline.
- No external template engines (Fluid/Liquid/Scriban).
- No webhook-driven delivery tracking yet (planned later).

## High-level flow

1) A user action or domain event enqueues an email outbox event.
2) The outbox worker claims the event and dispatches a messaging handler.
3) The handler renders the email template (Blazor component), wraps it with the
   shared HTML layout, and stores the HTML body in blob storage.
4) The handler sends the email through the configured provider (Postmark).
5) A MessagingMessage row is saved for audit, idempotency, and troubleshooting.

## Template strategy

We render email bodies using Razor components (Blazor) and a shared HTML layout.
This keeps templates in the Kokenz codebase without reintroducing MVC or adding a
new template engine.

- Body templates live in `Kokenz.Web/Modules/Messaging/Templates/*.razor`.
- The shared HTML layout is a static file copied from OpticalService:
  `Kokenz.Web/Modules/Messaging/Templates/email-template.html`.
- The layout contains a `{email-body}` placeholder that is replaced at runtime.
- The layout also supports `{base-url}` and `{asset-base-url}` placeholders for
  environment-specific links and assets.

Key services:
- `RazorComponentEmailTemplateRenderer`: renders a component to an HTML string.
- `EmailLayoutService`: loads the layout file and injects the body.
- `EmailComposer`: builds subject + HTML + text + preview for each template.

## Storage strategy

All message bodies are stored in Azure Blob Storage using a single container
named `kokenz`. Each module writes to its own prefix:

- Media assets: `media/...`
- Messaging bodies: `messaging/...`

This avoids container sprawl while keeping blob paths organized.
The messaging body storage path pattern is:

`messaging/email/{yyyy}/{mm}/{requestId}-{slug}.html`

The database stores only a reference to the blob path, checksum, and size.

## Audit and idempotency

Messages are tracked in the `MessagingMessages` table (schema `messaging`).
Important fields include:
- `Id` (request id), `MessageType`, `TemplateKey`, `Channel`
- recipient/sender details
- provider and provider message id
- status, attempt count, last error
- blob path + checksum + size
- payload + metadata JSON
- preview text for quick inspection

Request ids are generated at enqueue time and used as:
- the outbox dedup key
- the primary key for `MessagingMessages`

If a message has already reached a terminal state (Submitted/Delivered/etc),
retries will not re-send.

## Outbox events currently supported

- Email confirmation
- Password reset (link)
- Password reset (code)
- Welcome email
- Parent PIN reset
- Parent PIN reset completed

Event types live in `Kokenz.Web/Shared/Messaging/Emails/Events` for messaging-owned
emails. Auth-owned contracts (like parent PIN reset) live in
`Kokenz.Web/Shared/Auth/Profiles/Events`. All email events implement
`IEventWithRequestId` for idempotency.

## Provider: Postmark

Postmark is the initial provider. The sender supports metadata, tags, and
message stream selection. The implementation lives in:

`Kokenz.Web/Modules/Messaging/Providers/Email/PostmarkEmailSender.cs`

## Configuration

Add settings in `Kokenz.Web/appsettings.json` (or user secrets):

```json
"Messaging": {
  "Email": {
    "DeliveryEnabled": true,
    "FromEmailAddress": "",
    "FromName": "",
    "ReplyToEmailAddress": "",
    "ReplyToName": ""
  },
  "Postmark": {
    "ServerToken": "",
    "MessageStream": ""
  },
  "BodyStorage": {
    "RootPrefix": "messaging"
  },
  "Templates": {
    "LayoutTemplatePath": "Modules/Messaging/Templates/email-template.html",
    "BaseUrl": "https://kokenz.com",
    "AssetBaseUrl": "https://kokenz.com"
  }
}
```

AppHost will pass Postmark settings into the web app when configured.

In Development, set `Messaging:Email:DeliveryEnabled=false` to prevent sending externally (for example, when running
the automated test suite). When disabled, Kokenz uses the stub sender and still records messages as "submitted"
without contacting Postmark.

## Adding a new email template

1) Create a Razor component in `Modules/Messaging/Templates`.
2) Add a model in `Modules/Messaging/Templates/Models`.
3) Add a method in `EmailComposer` to render the template and build subject/text.
4) Add a new outbox event and handler that calls `EmailDispatchService`.

## Future extensions

Planned improvements:
- Webhook ingestion for delivery, opens, and bounces.
- Provider failover and multi-provider routing.
- Additional mediums (SMS, push) using the same outbox + storage pattern.
