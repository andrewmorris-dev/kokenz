using System.Reflection;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Platform.Core.Data.Seeder;

/// <summary>
/// Base infrastructure for executing database seeders with lookup synchronization support.
/// </summary>
/// <typeparam name="TSeeder">The concrete seeder implementation.</typeparam>
/// <typeparam name="TDb">The database abstraction used by the seeder.</typeparam>
public abstract class KokenzDbSeeder<TSeeder, TDb> : ISeeder where TDb : IKokenzDb
{
    /// <inheritdoc />
    public async Task Execute(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        try
        {
            var seederName = typeof(TSeeder).FullName ?? typeof(TSeeder).Name;
            var verbose = string.Equals(
                Environment.GetEnvironmentVariable("Kokenz_SEED_LOG_VERBOSE"),
                "1",
                StringComparison.OrdinalIgnoreCase);

            if (verbose)
            {
                Console.WriteLine($"[KokenzDbSeeder] {seederName}: Resolving dependencies...");
            }

            var db = serviceProvider.GetRequiredService<TDb>();
            var options = serviceProvider.GetService<IOptions<SeederOptions<TSeeder>>>()?.Value ?? new SeederOptions<TSeeder>();
            var runMode = options.RunMode;
            var shouldSeedData = false;

            if (verbose)
            {
                Console.WriteLine($"[KokenzDbSeeder] {seederName}: Dependencies resolved.");
            }

            if (verbose)
            {
                Console.WriteLine($"[KokenzDbSeeder] {seederName}: Seeding lookups...");
            }
            await SeedLookups(db, cancellationToken);

            if (verbose)
            {
                Console.WriteLine($"[KokenzDbSeeder] {seederName}: Applying views...");
            }
            await ApplyViews(db, serviceProvider, cancellationToken);

            switch (runMode)
            {
                case RunMode.RunAlways:
                    shouldSeedData = true;
                    break;
                case RunMode.SingleRun:
                case RunMode.RunOnFirstLoadOnly:
                    shouldSeedData = !db.SeederLogs.Any(x => x.SeederName == seederName);
                    break;
            }

            if (!shouldSeedData)
            {
                if (verbose)
                {
                    Console.WriteLine($"[KokenzDbSeeder] {seederName}: Skipping data seed due to run mode.");
                }
                return;
            }

            if (verbose)
            {
                Console.WriteLine($"[KokenzDbSeeder] {seederName}: Seeding data...");
            }
            await SeedData(db, serviceProvider, cancellationToken);

            db.SeederLogs.Add(new SeederLog
            {
                SeederName = seederName,
                RunMode = runMode.ToString(),
                RunAt = DateTime.UtcNow
            });

            var finished = await db.SaveChangesAsync(cancellationToken);
            Console.WriteLine($"Seeder '{seederName}' completed. Changes saved: {finished}");

        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            throw;
        }
    }

    /// <summary>
    /// Applies database views, ensuring dependent queries exist before data seeding runs.
    /// </summary>
    protected abstract Task ApplyViews(TDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken);

    /// <summary>
    /// Seeds data specific to the derived context.
    /// </summary>
    protected abstract Task SeedData(TDb db, IServiceProvider serviceProvider, CancellationToken cancellationToken);

    private static async Task SeedLookups(TDb dbContext, CancellationToken cancellationToken)
    {
        var processedTypes = new HashSet<Type>();
        var dbContextType = dbContext.GetType();
        var dbSetProperties = dbContextType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(prop => prop.PropertyType.IsGenericType &&
                           prop.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>));

        foreach (var prop in dbSetProperties)
        {
            var entityType = prop.PropertyType.GetGenericArguments()[0];
            if (!processedTypes.Add(entityType))
            {
                continue;
            }

            if (!IsSubclassOfGeneric(entityType, typeof(LookupEntity<>)))
            {
                continue;
            }

            var baseType = entityType.BaseType;
            if (baseType is not { IsGenericType: true } ||
                baseType.GetGenericTypeDefinition() != typeof(LookupEntity<>))
            {
                continue;
            }

            var enumType = baseType.GetGenericArguments()[0];
            var method = typeof(KokenzDbSeeder<TSeeder, TDb>).GetMethod(nameof(SeedLookupAsync), BindingFlags.NonPublic | BindingFlags.Static);
            if (method is null)
            {
                continue;
            }

            var genericMethod = method.MakeGenericMethod(entityType, enumType);
            await (Task)genericMethod.Invoke(null, [dbContext, cancellationToken])!;
        }

        return;

        static bool IsSubclassOfGeneric(Type type, Type generic)
        {
            while (type is not null && type != typeof(object))
            {
                var current = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
                if (current == generic)
                {
                    return true;
                }

                type = type.BaseType!;
            }

            return false;
        }
    }

    private static async Task SeedLookupAsync<TLookup, TEnum>(DbContext dbContext, CancellationToken cancellationToken)
        where TLookup : LookupEntity<TEnum>, new()
        where TEnum : KokenzEnum<TEnum>
    {
        var dbSet = dbContext.Set<TLookup>();

        var enumMembers = KokenzEnum<TEnum>.List
            .Select(e => new
            {
                Value = e.Value,
                Name = e.Name,
                ShortName = GetOptionalString(e, "ShortName"),
                Description = GetOptionalString(e, "Description"),
                SortOrder = e.Value
            })
            .ToList();

        var existingRows = await dbSet.ToListAsync(cancellationToken);

        foreach (var member in enumMembers)
        {
            var lookupRow = existingRows.FirstOrDefault(r => r.Id == member.Value);
            if (lookupRow is null)
            {
                lookupRow = new TLookup
                {
                    Id = member.Value,
                    Name = member.Name,
                    ShortName = member.ShortName,
                    Description = member.Description,
                    SortOrder = member.SortOrder
                };
                dbSet.Add(lookupRow);
            }
            else if (lookupRow.Name != member.Name ||
                     lookupRow.ShortName != member.ShortName ||
                     lookupRow.Description != member.Description ||
                     lookupRow.SortOrder != member.SortOrder)
            {
                lookupRow.Name = member.Name;
                lookupRow.ShortName = member.ShortName;
                lookupRow.Description = member.Description;
                lookupRow.SortOrder = member.SortOrder;
                dbSet.Update(lookupRow);
            }
        }

        var validValues = enumMembers.Select(m => m.Value).ToHashSet();
        foreach (var row in existingRows.Where(row => !validValues.Contains(row.Id)))
        {
            dbSet.Remove(row);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        static string? GetOptionalString(KokenzEnum<TEnum> value, string propertyName)
        {
            var property = value.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.FlattenHierarchy);
            if (property is null || property.PropertyType != typeof(string))
            {
                return null;
            }

            return property.GetValue(value) as string;
        }
    }
}
