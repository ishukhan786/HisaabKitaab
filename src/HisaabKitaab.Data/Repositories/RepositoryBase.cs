using HisaabKitaab.Core.Entities;
using HisaabKitaab.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HisaabKitaab.Data.Repositories;

public class RepositoryBase<T> : IRepository<T> where T : BaseEntity
{
    protected readonly AppDbContext Context;
    protected readonly DbSet<T> DbSet;

    public RepositoryBase(AppDbContext context)
    {
        Context = context;
        DbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await DbSet.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
        => await DbSet.AsNoTracking().ToListAsync(cancellationToken);

    public virtual async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        entity.CreatedAt = DateTime.UtcNow;
        await DbSet.AddAsync(entity, cancellationToken);
        await Context.SaveChangesAsync(cancellationToken);

        Context.ChangeLogs.Add(new ChangeLogEntry
        {
            EntityName = typeof(T).Name,
            EntityId = entity.Id,
            Action = "Created",
            Summary = $"{typeof(T).Name} #{entity.Id} created",
            ChangedAt = DateTime.UtcNow
        });
        await Context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public virtual async Task UpdateAsync(T entity, CancellationToken cancellationToken = default)
    {
        var tracked = await DbSet.FirstOrDefaultAsync(e => e.Id == entity.Id, cancellationToken);
        if (tracked is not null)
        {
            var createdAt = tracked.CreatedAt;
            Context.Entry(tracked).CurrentValues.SetValues(entity);
            tracked.CreatedAt = createdAt;
            tracked.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            entity.UpdatedAt = DateTime.UtcNow;
            DbSet.Update(entity);
        }

        Context.ChangeLogs.Add(new ChangeLogEntry
        {
            EntityName = typeof(T).Name,
            EntityId = entity.Id,
            Action = "Updated",
            Summary = $"{typeof(T).Name} #{entity.Id} updated",
            ChangedAt = DateTime.UtcNow
        });
        await Context.SaveChangesAsync(cancellationToken);
    }

    public virtual async Task SoftDeleteAsync(int id, string? summary = null, CancellationToken cancellationToken = default)
    {
        var entity = await DbSet.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (entity is null) return;

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;

        Context.ChangeLogs.Add(new ChangeLogEntry
        {
            EntityName = typeof(T).Name,
            EntityId = entity.Id,
            Action = "Deleted",
            Summary = summary ?? $"{typeof(T).Name} #{entity.Id} soft-deleted",
            ChangedAt = DateTime.UtcNow
        });
        await Context.SaveChangesAsync(cancellationToken);
    }

    public virtual async Task RestoreAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await DbSet.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (entity is null) return;

        entity.IsDeleted = false;
        entity.DeletedAt = null;
        entity.UpdatedAt = DateTime.UtcNow;

        Context.ChangeLogs.Add(new ChangeLogEntry
        {
            EntityName = typeof(T).Name,
            EntityId = entity.Id,
            Action = "Restored",
            Summary = $"{typeof(T).Name} #{entity.Id} restored",
            ChangedAt = DateTime.UtcNow
        });
        await Context.SaveChangesAsync(cancellationToken);
    }
}
