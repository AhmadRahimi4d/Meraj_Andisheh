using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MerajAndisheh.Infrastructure.Home;

/// <summary>
/// مدیریت اسلایدر اصلی (layout.manage، مرحله‌ی ۱۸). تصویر با FileUploadService مرحله‌ی ۷ در محل «عمومی» ذخیره می‌شود
/// (فقط تصویر؛ از /media نمایش داده می‌شود). هنگام تعویض یا حذف، فایل قدیمی هم پاک می‌شود.
/// ترتیب با جابه‌جایی یک‌جا بالا/پایین تغییر می‌کند.
/// </summary>
public sealed class HeroSlideAdminService(
    AppDbContext db,
    FileUploadService uploads,
    IFileStorage storage,
    ILogger<HeroSlideAdminService> logger)
{
    public async Task<IReadOnlyList<HeroSlideRow>> ListAsync(CancellationToken cancellationToken = default)
    {
        var slides = await db.HeroSlides
            .AsNoTracking()
            .Include(s => s.AgeGroups)
            .OrderBy(s => s.SortOrder)
            .ThenBy(s => s.Id)
            .ToListAsync(cancellationToken);

        var groupNames = await db.AgeGroups.AsNoTracking().ToDictionaryAsync(a => a.Id, a => a.Name, cancellationToken);

        return slides.Select(s => ToRow(s, groupNames)).ToList();
    }

    public async Task<HeroSlideRow?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var slide = await db.HeroSlides.AsNoTracking().Include(s => s.AgeGroups).FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (slide is null) return null;

        var groupNames = await db.AgeGroups.AsNoTracking().ToDictionaryAsync(a => a.Id, a => a.Name, cancellationToken);
        return ToRow(slide, groupNames);
    }

    public async Task<HomeResult> SaveAsync(HeroSlideSaveRequest request, int actingUserId, CancellationToken cancellationToken = default)
    {
        var title = TaxonomyNameRules.Clean(request.Title);
        if (title.Length == 0) return HomeResult.Fail(HomeError.TitleRequired);
        if (title.Length > HomeRules.SlideTitleMaxLength) return HomeResult.Fail(HomeError.TitleTooLong, HomeRules.SlideTitleMaxLength);

        var subtitle = request.Subtitle?.Trim() ?? string.Empty;
        if (subtitle.Length > HomeRules.SlideSubtitleMaxLength) return HomeResult.Fail(HomeError.SubtitleTooLong, HomeRules.SlideSubtitleMaxLength);

        var link = HomeRules.NormalizeLink(request.LinkUrl, out var linkValid);
        if (!linkValid) return HomeResult.Fail(HomeError.LinkInvalid);
        if (link is not null && link.Length > HomeRules.LinkMaxLength) return HomeResult.Fail(HomeError.LinkTooLong, HomeRules.LinkMaxLength);

        // رده‌های سنی هدف: هرکدام باید موجود باشد؛ خالی = برای همه
        var groupIds = (request.AgeGroupIds ?? []).Distinct().ToList();
        if (groupIds.Count > 0 && await db.AgeGroups.CountAsync(a => groupIds.Contains(a.Id), cancellationToken) != groupIds.Count)
            return HomeResult.Fail(HomeError.AgeGroupNotFound);

        HeroSlide? entity = null;
        if (request.Id is not null)
        {
            entity = await db.HeroSlides.Include(s => s.AgeGroups).FirstOrDefaultAsync(s => s.Id == request.Id.Value, cancellationToken);
            if (entity is null) return HomeResult.Fail(HomeError.NotFound);
        }

        if (entity is null && request.Image is null) return HomeResult.Fail(HomeError.ImageRequired);

        // تصویر فقط بعد از درست بودن بقیه‌ی فیلدها ذخیره می‌شود تا فایل بی‌صاحب نماند
        string? newImageKey = null;
        if (request.Image is not null)
        {
            var upload = await uploads.UploadAsync(request.Image, request.ImageFileName, StorageArea.Public, cancellationToken);
            if (!upload.Succeeded) return HomeResult.ImageFail(upload.Error!.Value, upload.LimitMb);

            newImageKey = upload.File!.Key;
        }

        var isNew = entity is null;
        var oldImageKey = entity?.ImageKey;

        if (entity is null)
        {
            var last = await db.HeroSlides.MaxAsync(s => (int?)s.SortOrder, cancellationToken) ?? 0;
            entity = new HeroSlide { SortOrder = last + 1 };
            db.HeroSlides.Add(entity);
        }

        entity.Title = title;
        entity.Subtitle = subtitle.Length == 0 ? null : subtitle;
        entity.LinkUrl = link;
        entity.IsActive = request.IsActive;

        // ستون قدیمیِ تک‌رده‌ای دیگر معنی ندارد؛ هر ذخیره آن را خالی می‌کند تا هرگز دوباره منتقل نشود
        entity.AgeGroupId = null;

        // فقط تفاوت اعمال می‌شود (حذف و افزودنِ هم‌زمانِ یک کلید در یک ذخیره خطا می‌دهد)
        entity.AgeGroups.RemoveAll(g => !groupIds.Contains(g.AgeGroupId));
        foreach (var groupId in groupIds.Where(id => entity.AgeGroups.All(g => g.AgeGroupId != id)))
        {
            entity.AgeGroups.Add(new HeroSlideAgeGroup { AgeGroupId = groupId });
        }
        if (newImageKey is not null) entity.ImageKey = newImageKey;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            if (newImageKey is not null) await TryDeleteFileAsync(newImageKey);
            throw;
        }

        if (oldImageKey is not null && oldImageKey != entity.ImageKey) await TryDeleteFileAsync(oldImageKey);

        logger.LogInformation("Hero slide {SlideId} {Action} by user {ActorId}", entity.Id, isNew ? "created" : "updated", actingUserId);
        return HomeResult.Ok(entity.Id);
    }

    public async Task<HomeResult> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var entity = await db.HeroSlides.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (entity is null) return HomeResult.Fail(HomeError.NotFound);

        entity.IsActive = isActive;
        await db.SaveChangesAsync(cancellationToken);
        return HomeResult.Done;
    }

    /// <summary>direction منفی ← یک جا بالاتر؛ مثبت ← یک جا پایین‌تر. جابه‌جایی ناممکن (اولی/آخری) بی‌اثر و موفق است.</summary>
    public async Task<HomeResult> MoveAsync(int id, int direction, CancellationToken cancellationToken = default)
    {
        var ordered = await db.HeroSlides.OrderBy(s => s.SortOrder).ThenBy(s => s.Id).ToListAsync(cancellationToken);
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
        var entity = await db.HeroSlides.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (entity is null) return HomeResult.Fail(HomeError.NotFound);

        var imageKey = entity.ImageKey;

        db.HeroSlides.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrEmpty(imageKey)) await TryDeleteFileAsync(imageKey);

        logger.LogInformation("Hero slide {SlideId} deleted by user {ActorId}", id, actingUserId);
        return HomeResult.Done;
    }

    private static HeroSlideRow ToRow(HeroSlide slide, IReadOnlyDictionary<int, string> groupNames)
    {
        var ids = slide.AgeGroups.Select(g => g.AgeGroupId).OrderBy(id => id).ToList();
        var names = ids.Where(groupNames.ContainsKey).Select(id => groupNames[id]).ToList();

        return new HeroSlideRow(
            slide.Id, slide.Title, slide.Subtitle, StorageKeyRules.PublicUrlFor(slide.ImageKey), slide.LinkUrl,
            slide.SortOrder, slide.IsActive, ids, names);
    }

    /// <summary>پاک‌کردن فایل بهترین‌تلاش است: خطای دیسک نباید عملیات اصلی (که در دیتابیس انجام شده) را خراب کند.</summary>
    private async Task TryDeleteFileAsync(string key)
    {
        try
        {
            await storage.DeleteAsync(key);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            logger.LogWarning(ex, "Could not delete stored file {Key}", key);
        }
    }
}
