using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MerajAndisheh.Infrastructure.Home;

/// <summary>
/// مدیریت قفسه‌های صفحه‌ی اصلی (layout.manage، مرحله‌ی ۱۸): افزودن، ویرایش، ترتیب، نمایان/پنهان و حذف.
/// قفسه‌ی ByTopic موضوع می‌خواهد؛ برای بقیه‌ی انواع موضوع نگه داشته نمی‌شود.
/// </summary>
public sealed class HomeShelfAdminService(AppDbContext db, ILogger<HomeShelfAdminService> logger)
{
    public async Task<IReadOnlyList<HomeShelfRow>> ListAsync(CancellationToken cancellationToken = default)
    {
        var shelves = await db.HomeShelves
            .AsNoTracking()
            .OrderBy(s => s.SortOrder)
            .ThenBy(s => s.Id)
            .ToListAsync(cancellationToken);

        var topicNames = await db.Topics.AsNoTracking().ToDictionaryAsync(t => t.Id, t => t.Name, cancellationToken);

        return shelves.Select(s => ToRow(s, topicNames)).ToList();
    }

    public async Task<HomeShelfRow?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var shelf = await db.HomeShelves.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (shelf is null) return null;

        var topicNames = await db.Topics.AsNoTracking().ToDictionaryAsync(t => t.Id, t => t.Name, cancellationToken);
        return ToRow(shelf, topicNames);
    }

    public async Task<HomeResult> SaveAsync(HomeShelfSaveRequest request, int actingUserId, CancellationToken cancellationToken = default)
    {
        var title = TaxonomyNameRules.Clean(request.Title);
        if (title.Length == 0) return HomeResult.Fail(HomeError.TitleRequired);
        if (title.Length > HomeRules.ShelfTitleMaxLength) return HomeResult.Fail(HomeError.TitleTooLong, HomeRules.ShelfTitleMaxLength);

        if (!Enum.IsDefined(request.Type)) return HomeResult.Fail(HomeError.NotFound);

        int? topicId = null;
        if (request.Type == HomeShelfType.ByTopic)
        {
            if (request.TopicId is not int requestedTopic) return HomeResult.Fail(HomeError.TopicRequired);
            if (!await db.Topics.AnyAsync(t => t.Id == requestedTopic, cancellationToken)) return HomeResult.Fail(HomeError.TopicNotFound);

            topicId = requestedTopic;
        }

        HomeShelf? entity = null;
        if (request.Id is not null)
        {
            entity = await db.HomeShelves.FirstOrDefaultAsync(s => s.Id == request.Id.Value, cancellationToken);
            if (entity is null) return HomeResult.Fail(HomeError.NotFound);
        }

        var isNew = entity is null;
        if (entity is null)
        {
            var last = await db.HomeShelves.MaxAsync(s => (int?)s.SortOrder, cancellationToken) ?? 0;
            entity = new HomeShelf { SortOrder = last + 1 };
            db.HomeShelves.Add(entity);
        }

        entity.Title = title;
        entity.Type = request.Type;
        entity.TopicId = topicId;
        entity.IsVisible = request.IsVisible;

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Home shelf {ShelfId} {Action} by user {ActorId}", entity.Id, isNew ? "created" : "updated", actingUserId);
        return HomeResult.Ok(entity.Id);
    }

    public async Task<HomeResult> SetVisibleAsync(int id, bool isVisible, CancellationToken cancellationToken = default)
    {
        var entity = await db.HomeShelves.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (entity is null) return HomeResult.Fail(HomeError.NotFound);

        entity.IsVisible = isVisible;
        await db.SaveChangesAsync(cancellationToken);
        return HomeResult.Done;
    }

    /// <summary>direction منفی ← یک جا بالاتر؛ مثبت ← یک جا پایین‌تر. جابه‌جایی ناممکن بی‌اثر و موفق است.</summary>
    public async Task<HomeResult> MoveAsync(int id, int direction, CancellationToken cancellationToken = default)
    {
        var ordered = await db.HomeShelves.OrderBy(s => s.SortOrder).ThenBy(s => s.Id).ToListAsync(cancellationToken);
        if (!ordered.Any(s => s.Id == id)) return HomeResult.Fail(HomeError.NotFound);

        var newOrder = ReorderRules.Move(ordered.Select(s => s.Id).ToList(), id, direction);
        if (newOrder is null) return HomeResult.Done;

        var byId = ordered.ToDictionary(s => s.Id);
        for (var i = 0; i < newOrder.Count; i++) byId[newOrder[i]].SortOrder = i + 1;

        await db.SaveChangesAsync(cancellationToken);
        return HomeResult.Done;
    }

    public async Task<HomeResult> DeleteAsync(int id, int actingUserId, CancellationToken cancellationToken = default)
    {
        var entity = await db.HomeShelves.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (entity is null) return HomeResult.Fail(HomeError.NotFound);

        db.HomeShelves.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Home shelf {ShelfId} deleted by user {ActorId}", id, actingUserId);
        return HomeResult.Done;
    }

    private static HomeShelfRow ToRow(HomeShelf shelf, IReadOnlyDictionary<int, string> topicNames)
    {
        string? topicName = null;
        if (shelf.TopicId is int topicId && topicNames.TryGetValue(topicId, out var name)) topicName = name;

        return new HomeShelfRow(shelf.Id, shelf.Title, shelf.Type, shelf.TopicId, topicName, shelf.SortOrder, shelf.IsVisible);
    }
}
