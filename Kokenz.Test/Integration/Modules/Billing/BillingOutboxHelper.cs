using System.Text.Json;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Platform.Base;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Test.Integration.Modules.Billing;

internal static class BillingOutboxHelper
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task<(long? MessageId, TEvent? Event)> FindOutboxEventAsync<TEvent>(
        AppDb db,
        Func<TEvent, bool> predicate)
    {
        var eventType = OutboxEventName.Resolve(typeof(TEvent));
        var outboxMessages = await db.OutboxMessages.AsNoTracking()
            .Where(message => message.MessageType == eventType)
            .OrderByDescending(message => message.Id)
            .ToListAsync();

        foreach (var message in outboxMessages)
        {
            var parsed = JsonSerializer.Deserialize<TEvent>(message.PayloadJson, JsonOptions);
            if (parsed is not null && predicate(parsed))
            {
                return (message.Id, parsed);
            }
        }

        return (null, default);
    }
}
