using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.App.Profiles.Stores;
using Kokenz.Shared.Offline;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Offline;

public sealed class SqliteOfflineStore(OfflineDbContext db) : IProfileStore, IOfflineCommandStore
{
    private static readonly SemaphoreSlim InitLock = new(1, 1);
    private static bool _initialized;

    public event Action? ProfilesChanged;

    public async Task<IReadOnlyList<ProfileSummary>> GetProfilesAsync(CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        var entities = await db.Profiles
            .OrderBy(profile => profile.Type)
            .ThenBy(profile => profile.Name)
            .ToListAsync(cancellationToken);

        return entities.Select(ToSummary).ToList();
    }

    public async Task UpsertProfilesAsync(IEnumerable<ProfileSummary> profiles, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        foreach (var profile in profiles)
        {
            var entity = await db.Profiles.FindAsync([profile.Id], cancellationToken);
            if (entity is null)
            {
                db.Profiles.Add(ToEntity(profile));
            }
            else
            {
                Apply(profile, entity);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        ProfilesChanged?.Invoke();
    }

    public async Task UpsertProfileAsync(ProfileSummary profile, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        var entity = await db.Profiles.FindAsync([profile.Id], cancellationToken);
        if (entity is null)
        {
            db.Profiles.Add(ToEntity(profile));
        }
        else
        {
            Apply(profile, entity);
        }

        await db.SaveChangesAsync(cancellationToken);
        ProfilesChanged?.Invoke();
    }

    public async Task RemoveProfileAsync(Guid profileId, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        var entity = await db.Profiles.FindAsync([profileId], cancellationToken);
        if (entity is null)
        {
            return;
        }

        db.Profiles.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        ProfilesChanged?.Invoke();
    }

    public async Task<Guid?> GetActiveProfileIdAsync(CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        var active = await db.ActiveProfiles.FindAsync(["current"], cancellationToken);
        return active?.ProfileId;
    }

    public async Task SetActiveProfileAsync(Guid? profileId, DateTimeOffset selectedOn, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        var active = await db.ActiveProfiles.FindAsync(["current"], cancellationToken);
        if (active is null)
        {
            db.ActiveProfiles.Add(new OfflineActiveProfileEntity
            {
                Key = "current",
                ProfileId = profileId,
                SelectedOn = selectedOn
            });
        }
        else
        {
            active.ProfileId = profileId;
            active.SelectedOn = selectedOn;
        }

        await db.SaveChangesAsync(cancellationToken);
        ProfilesChanged?.Invoke();
    }

    public async Task EnqueueAsync(OfflineCommand command, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        db.Commands.Add(ToEntity(command));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OfflineCommand>> GetPendingAsync(int maxBatch, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        var entities = await db.Commands
            .Where(command => command.Status == (int)OfflineCommandStatus.Pending)
            .OrderBy(command => command.CreatedOn)
            .Take(maxBatch)
            .ToListAsync(cancellationToken);

        return entities.Select(ToCommand).ToList();
    }

    public async Task UpdateAsync(OfflineCommand command, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        var entity = await db.Commands.FindAsync([command.Id], cancellationToken);
        if (entity is null)
        {
            db.Commands.Add(ToEntity(command));
        }
        else
        {
            Apply(command, entity);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(Guid commandId, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        var entity = await db.Commands.FindAsync([commandId], cancellationToken);
        if (entity is null)
        {
            return;
        }

        db.Commands.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static ProfileSummary ToSummary(OfflineProfileEntity entity)
        => new(
            entity.Id,
            entity.Name,
            ProfileTypeExtensions.FromApi(entity.Type),
            entity.IsActive,
            entity.RequiresPin,
            entity.IsPinLocked,
            (SyncStatus)entity.SyncStatus,
            entity.LastModifiedOn);

    private static OfflineProfileEntity ToEntity(ProfileSummary profile)
        => new()
        {
            Id = profile.Id,
            Name = profile.Name,
            Type = profile.Type.ToApiString(),
            IsActive = profile.IsActive,
            RequiresPin = profile.RequiresPin,
            IsPinLocked = profile.IsPinLocked,
            SyncStatus = (int)profile.SyncStatus,
            LastModifiedOn = profile.LastModifiedOn
        };

    private static void Apply(ProfileSummary profile, OfflineProfileEntity entity)
    {
        entity.Name = profile.Name;
        entity.Type = profile.Type.ToApiString();
        entity.IsActive = profile.IsActive;
        entity.RequiresPin = profile.RequiresPin;
        entity.IsPinLocked = profile.IsPinLocked;
        entity.SyncStatus = (int)profile.SyncStatus;
        entity.LastModifiedOn = profile.LastModifiedOn;
    }

    private static OfflineCommand ToCommand(OfflineCommandEntity entity)
        => new(
            entity.Id,
            entity.Type,
            entity.Payload,
            entity.CreatedOn,
            (OfflineCommandStatus)entity.Status,
            entity.AttemptCount,
            entity.LastAttemptOn,
            entity.LastError);

    private static OfflineCommandEntity ToEntity(OfflineCommand command)
        => new()
        {
            Id = command.Id,
            Type = command.Type,
            Payload = command.Payload,
            Status = (int)command.Status,
            AttemptCount = command.AttemptCount,
            CreatedOn = command.CreatedOn,
            LastAttemptOn = command.LastAttemptOn,
            LastError = command.LastError
        };

    private static void Apply(OfflineCommand command, OfflineCommandEntity entity)
    {
        entity.Type = command.Type;
        entity.Payload = command.Payload;
        entity.Status = (int)command.Status;
        entity.AttemptCount = command.AttemptCount;
        entity.CreatedOn = command.CreatedOn;
        entity.LastAttemptOn = command.LastAttemptOn;
        entity.LastError = command.LastError;
    }

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_initialized)
        {
            return;
        }

        await InitLock.WaitAsync(cancellationToken);
        try
        {
            if (_initialized)
            {
                return;
            }

            await db.Database.EnsureCreatedAsync(cancellationToken);
            _initialized = true;
        }
        finally
        {
            InitLock.Release();
        }
    }
}
