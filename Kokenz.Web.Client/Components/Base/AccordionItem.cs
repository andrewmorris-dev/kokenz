using Microsoft.AspNetCore.Components;

namespace Kokenz.Web.Client.Components.Base;

public sealed record AccordionItem(string Title, RenderFragment Content);
