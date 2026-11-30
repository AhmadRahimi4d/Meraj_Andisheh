using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MerajAndisheh.Infrastructure.Content;

/// <summary>
/// مدیریت محتوا از پنل (content.manage؛ مرحله‌ی ۹): فهرست و جستجو، ذخیره‌ی پیش‌نویس با همه‌ی تب‌های فرم
/// (اطلاعات، فایل‌ها، منابع، طبقه‌بندی، مخاطب)، انتشار با قواعد ۳.۳، بایگانی و بازگرداندن به پیش‌نویس.
/// حذف واقعی وجود ندارد (۶.۷). متن مقاله پیش از ذخیره پاک‌سازی می‌شود و SearchText نرمال (۳.۷) هنگام ذخیره ساخته می‌شود.
/// نشانی (slug) هنگام ساخت از عنوان ساخته می‌شود و بعد از آن ثابت می‌ماند.
/// </summary>
public sealed class ContentAdminService(
    AppDbContext db,
    FileUploadService uploads,
    IFileStorage storage,
    IContentHtmlSanitizer sanitizer,
    ContentPublishValidator publishValidator,
    IClock clock,
    ILogger<ContentAdminService> logger)
{
    private const int MaxPageSize = 100;

    // ---------------------------------------------------------------- خواندن

    public async Task<PagedResult<ContentRow>> SearchAsync(
        string? query, ContentStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        IQueryable<ContentItem> items = db.ContentItems.AsNoTracking();

        if (status is not null)
        {
            var wanted = status.Value;
            items = items.Where(c => c.Status == wanted);
        }

        var term = TaxonomyNameRules.Clean(query);
        if (term.Length > 0) items = items.Where(c => c.Title.Contains(term) || c.Slug.Contains(term));

        var total = await items.CountAsync(cancellationToken);

        var rows = await items
            .OrderByDescending(c => c.UpdatedAt)
            .ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new ContentRow(c.Id, c.Title, c.Slug, c.Format, c.Status, c.UpdatedAt, c.PublishedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<ContentRow>(rows, page, pageSize, total);
    }

    public async Task<ContentEditModel?> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        var c = await db.ContentItems
            .AsNoTracking()
            .Include(x => x.Files)
            .Include(x => x.Sources)
            .Include(x => x.Topics)
            .Include(x => x.Tags)
            .Include(x => x.People)
            .Include(x => x.AgeGroups)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (c is null) return null;

        return new ContentEditModel(
            c.Id, c.Title, c.Slug, c.Summary, c.Format, c.Body, c.ImpactLevelId, c.ReadWatchMinutes, c.IsFeatured, c.Status,
            StorageKeyRules.PublicUrlFor(c.ThumbnailKey),
            c.Files.OrderBy(f => f.SortOrder).ThenBy(f => f.Id)
                .Select(f => new ContentFileRow(f.Id, f.Kind, f.StorageType, f.OriginalFileName, f.MimeType, f.SizeBytes, f.ExternalUrl, f.IsDownloadable))
                .ToList(),
            c.Sources.OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
                .Select(s => new ContentSourceRow(s.Title, s.Url, s.Note))
                .ToList(),
            c.Topics.Select(t => t.TopicId).ToList(),
            c.Tags.Select(t => t.TagId).ToList(),
            c.People.Select(p => p.PersonId).ToList(),
            c.AgeGroups.Select(a => a.AgeGroupId).ToList());
    }

    // ---------------------------------------------------------------- ذخیره

    public async Task<ContentSaveResult> SaveAsync(ContentSaveRequest request, int actingUserId, CancellationToken cancellationToken = default)
    {
        // ۱) بررسی ورودی‌های ساده (بدون دیتابیس و دیسک)
        var title = TaxonomyNameRules.Clean(request.Title);
        if (title.Length == 0) return ContentSaveResult.Fail(ContentSaveError.TitleRequired);
        if (title.Length > ContentLimits.TitleMaxLength) return ContentSaveResult.Fail(ContentSaveError.TitleTooLong, ContentLimits.TitleMaxLength);

        var summary = request.Summary?.Trim() ?? string.Empty;
        if (summary.Length > ContentLimits.SummaryMaxLength) return ContentSaveResult.Fail(ContentSaveError.SummaryTooLong, ContentLimits.SummaryMaxLength);

        if (request.Format is null || !Enum.IsDefined(request.Format.Value)) return ContentSaveResult.Fail(ContentSaveError.FormatRequired);
        var format = request.Format.Value;

        var rawBody = request.Body ?? string.Empty;
        if (rawBody.Length > ContentLimits.BodyMaxLength) return ContentSaveResult.Fail(ContentSaveError.BodyTooLong, ContentLimits.BodyMaxLength);

        if (request.ReadWatchMinutes is < 0 or > ContentLimits.ReadWatchMaxMinutes)
            return ContentSaveResult.Fail(ContentSaveError.ReadWatchInvalid, ContentLimits.ReadWatchMaxMinutes);

        var sourcesResult = CleanSources(request.Sources, out var sources);
        if (sourcesResult is not null) return sourcesResult;

        string? externalUrl = null;
        if (!string.IsNullOrWhiteSpace(request.ExternalUrl))
        {
            if (request.ExternalKind == FileKind.Preview || !ExternalLinkRules.TryNormalize(request.ExternalUrl, out var normalized))
                return ContentSaveResult.Fail(ContentSaveError.ExternalUrlInvalid);

            externalUrl = normalized;
        }

        var hasNewFile = request.NewFile is not null;
        if (hasNewFile && externalUrl is not null && request.NewFileKind == FileKind.Main && request.ExternalKind == FileKind.Main)
            return ContentSaveResult.Fail(ContentSaveError.MainFileConflict);

        // نوع فایل تازه با نقشش (اصلی یا پیش‌نمایش) بخواند؛ پسوندِ ناشناخته را خود سرویس آپلود رد می‌کند
        if (request.NewFile is not null)
        {
            var extension = FileTypeRules.NormalizeExtension(OriginalFileNameRules.Sanitize(request.NewFile.FileName));
            if (extension is not null && FileTypeRules.TryGet(extension, out var fileCategory, out _))
            {
                if (request.NewFileKind == FileKind.Main && !ContentFileRules.IsMainFileAllowed(format, fileCategory, extension))
                    return ContentSaveResult.Fail(ContentSaveError.MainFileTypeMismatch);

                if (request.NewFileKind == FileKind.Preview && !ContentFileRules.IsPreviewFileAllowed(extension))
                    return ContentSaveResult.Fail(ContentSaveError.PreviewMustBePdf);
            }
        }

        // ۲) بارگذاری محتوای موجود و ارجاع‌ها
        ContentItem? entity = null;
        if (request.Id is not null)
        {
            var id = request.Id.Value;
            entity = await db.ContentItems
                .Include(x => x.Files)
                .Include(x => x.Sources)
                .Include(x => x.Topics)
                .Include(x => x.Tags)
                .Include(x => x.People)
                .Include(x => x.AgeGroups)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

            if (entity is null) return ContentSaveResult.Fail(ContentSaveError.NotFound);
        }

        if (request.ImpactLevelId is not null)
        {
            var impactId = request.ImpactLevelId.Value;
            if (!await db.ImpactLevels.AnyAsync(i => i.Id == impactId, cancellationToken))
                return ContentSaveResult.Fail(ContentSaveError.ImpactLevelNotFound);
        }

        // شناسه‌های نامعتبر نادیده گرفته می‌شود؛ نام‌ها برای SearchText لازم است
        var topicIds = request.TopicIds.Distinct().ToList();
        var tagIds = request.TagIds.Distinct().ToList();
        var personIds = request.PersonIds.Distinct().ToList();
        var ageGroupIds = request.AgeGroupIds.Distinct().ToList();

        var topics = await db.Topics.Where(t => topicIds.Contains(t.Id)).Select(t => new { t.Id, t.Name }).ToListAsync(cancellationToken);
        var tags = await db.Tags.Where(t => tagIds.Contains(t.Id)).Select(t => new { t.Id, t.Name }).ToListAsync(cancellationToken);
        var people = await db.People.Where(p => personIds.Contains(p.Id)).Select(p => new { p.Id, p.Name }).ToListAsync(cancellationToken);
        var validAgeGroupIds = await db.AgeGroups.Where(a => ageGroupIds.Contains(a.Id)).Select(a => a.Id).ToListAsync(cancellationToken);

        // ۳) ذخیره‌ی فایل‌های تازه (اگر بعداً چیزی خطا بدهد، همین‌ها پاک می‌شوند)
        var newKeys = new List<string>();

        string? newThumbnailKey = null;
        if (request.Thumbnail is not null)
        {
            var upload = await uploads.UploadAsync(request.Thumbnail.Stream, request.Thumbnail.FileName, StorageArea.Public, cancellationToken);
            if (!upload.Succeeded) return ContentSaveResult.UploadFail(ContentSaveError.ThumbnailInvalid, upload.Error!.Value, upload.LimitMb);

            newThumbnailKey = upload.File!.Key;
            newKeys.Add(newThumbnailKey);
        }

        StoredFile? newFile = null;
        if (request.NewFile is not null)
        {
            var upload = await uploads.UploadAsync(request.NewFile.Stream, request.NewFile.FileName, StorageArea.Private, cancellationToken);
            if (!upload.Succeeded)
            {
                await DeleteKeysAsync(newKeys);
                return ContentSaveResult.UploadFail(ContentSaveError.FileInvalid, upload.Error!.Value, upload.LimitMb);
            }

            newFile = upload.File!;
            newKeys.Add(newFile.Key);
        }

        // ۴) اعمال تغییرات روی موجودیت
        var now = clock.UtcNow;
        var isNew = entity is null;

        if (entity is null)
        {
            var existingSlugs = await db.ContentItems.Select(c => c.Slug).ToListAsync(cancellationToken);
            entity = new ContentItem
            {
                Slug = SlugGenerator.Generate(title, existingSlugs, ContentLimits.SlugMaxLength),
                Status = ContentStatus.Draft,
                LanguageCode = "fa",
                CreatedById = actingUserId,
                CreatedAt = now
            };
            db.ContentItems.Add(entity);
        }

        var keysToDelete = new List<string>();

        var cleanBody = sanitizer.Sanitize(rawBody);
        entity.Title = title;
        entity.Summary = summary;
        entity.Format = format;
        entity.Body = cleanBody.Length == 0 ? null : cleanBody;
        entity.ImpactLevelId = request.ImpactLevelId;
        entity.ReadWatchMinutes = request.ReadWatchMinutes;
        entity.IsFeatured = request.IsFeatured;
        entity.UpdatedAt = now;

        if (newThumbnailKey is not null)
        {
            if (entity.ThumbnailKey is not null) keysToDelete.Add(entity.ThumbnailKey);
            entity.ThumbnailKey = newThumbnailKey;
        }

        ApplyFiles(entity, request, newFile, externalUrl, keysToDelete);
        ApplySources(entity, sources);
        SyncLinks(entity.Topics, topics.Select(t => t.Id).ToList(), t => t.TopicId, id => new ContentTopic { TopicId = id });
        SyncLinks(entity.Tags, tags.Select(t => t.Id).ToList(), t => t.TagId, id => new ContentTag { TagId = id });
        SyncLinks(entity.People, people.Select(p => p.Id).ToList(), p => p.PersonId, id => new ContentPerson { PersonId = id });
        SyncLinks(entity.AgeGroups, validAgeGroupIds, a => a.AgeGroupId, id => new ContentAgeGroup { AgeGroupId = id });

        entity.SearchText = SearchTextNormalizer.Build(
            new List<string?> { title, summary, HtmlText.ToPlainText(entity.Body) }
                .Concat(topics.Select(t => t.Name))
                .Concat(tags.Select(t => t.Name))
                .Concat(people.Select(p => p.Name))
                .Concat(sources.Select(s => s.Title)));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await DeleteKeysAsync(newKeys);
            throw;
        }

        await DeleteKeysAsync(keysToDelete);

        logger.LogInformation("Content {ContentId} {Action} by user {ActorId}", entity.Id, isNew ? "created" : "updated", actingUserId);
        return ContentSaveResult.Ok(entity.Id);
    }

    // ---------------------------------------------------------------- وضعیت

    /// <summary>
    /// انتشار با قواعد ۳.۳ (عنوان، خلاصه، موضوع، منبع، قالب، فایل اصلی یا لینک یا متن مقاله، تصویر شاخص).
    /// اگر ناقص باشد همه‌ی شرط‌های ناقص برمی‌گردد و چیزی عوض نمی‌شود. زمان نخستین انتشار حفظ می‌شود.
    /// </summary>
    public async Task<ContentPublishOutcome> PublishAsync(int id, int actingUserId, CancellationToken cancellationToken = default)
    {
        var entity = await LoadWithRelationsAsync(id, cancellationToken);
        if (entity is null) return ContentPublishOutcome.Fail(ContentSaveError.NotFound);

        if (entity.Status == ContentStatus.Published) return ContentPublishOutcome.Published;

        var validation = publishValidator.Validate(entity);
        if (!validation.IsValid) return ContentPublishOutcome.Incomplete(validation.Errors);

        var now = clock.UtcNow;
        entity.Status = ContentStatus.Published;
        entity.PublishedAt ??= now;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Content {ContentId} published by user {ActorId}", id, actingUserId);
        return ContentPublishOutcome.Published;
    }

    /// <summary>بایگانی (به‌جای حذف): محتوا از سایت پنهان می‌شود ولی در پنل می‌ماند.</summary>
    public Task<ContentSaveResult> ArchiveAsync(int id, int actingUserId, CancellationToken cancellationToken = default)
        => ChangeStatusAsync(id, ContentStatus.Archived, [ContentStatus.Draft, ContentStatus.Published], actingUserId, cancellationToken);

    /// <summary>بازگرداندن محتوای منتشرشده یا بایگانی‌شده به پیش‌نویس.</summary>
    public Task<ContentSaveResult> MoveToDraftAsync(int id, int actingUserId, CancellationToken cancellationToken = default)
        => ChangeStatusAsync(id, ContentStatus.Draft, [ContentStatus.Published, ContentStatus.Archived], actingUserId, cancellationToken);

    private async Task<ContentSaveResult> ChangeStatusAsync(
        int id, ContentStatus target, ContentStatus[] allowedFrom, int actingUserId, CancellationToken cancellationToken)
    {
        var entity = await db.ContentItems.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (entity is null) return ContentSaveResult.Fail(ContentSaveError.NotFound);

        if (!allowedFrom.Contains(entity.Status)) return ContentSaveResult.Fail(ContentSaveError.InvalidStatus);

        entity.Status = target;
        entity.UpdatedAt = clock.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Content {ContentId} moved to {Status} by user {ActorId}", id, target, actingUserId);
        return ContentSaveResult.Ok(id);
    }

    // ---------------------------------------------------------------- جزئیات داخلی

    private Task<ContentItem?> LoadWithRelationsAsync(int id, CancellationToken cancellationToken)
        => db.ContentItems
            .Include(x => x.Files)
            .Include(x => x.Sources)
            .Include(x => x.Topics)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    /// <summary>منبع‌ها را پاک و اعتبارسنجی می‌کند؛ ردیف کاملاً خالی حذف می‌شود. null یعنی درست است.</summary>
    private static ContentSaveResult? CleanSources(IReadOnlyList<ContentSourceInput> input, out List<ContentSourceInput> cleaned)
    {
        cleaned = [];

        foreach (var source in input)
        {
            var title = TaxonomyNameRules.Clean(source.Title);
            var note = source.Note?.Trim() ?? string.Empty;
            var rawUrl = source.Url?.Trim() ?? string.Empty;

            if (title.Length == 0 && note.Length == 0 && rawUrl.Length == 0) continue;

            if (title.Length == 0) return ContentSaveResult.Fail(ContentSaveError.SourceTitleRequired);
            if (title.Length > ContentLimits.SourceTitleMaxLength) return ContentSaveResult.Fail(ContentSaveError.SourceTitleTooLong, ContentLimits.SourceTitleMaxLength);
            if (note.Length > ContentLimits.SourceNoteMaxLength) return ContentSaveResult.Fail(ContentSaveError.SourceNoteTooLong, ContentLimits.SourceNoteMaxLength);

            string? url = null;
            if (rawUrl.Length > 0)
            {
                if (!ExternalLinkRules.TryNormalize(rawUrl, out var normalized)) return ContentSaveResult.Fail(ContentSaveError.SourceUrlInvalid);
                url = normalized;
            }

            cleaned.Add(new ContentSourceInput(title, url, note.Length == 0 ? null : note));
        }

        return null;
    }

    private static void ApplySources(ContentItem entity, List<ContentSourceInput> sources)
    {
        entity.Sources.Clear();

        var order = 0;
        foreach (var source in sources)
        {
            entity.Sources.Add(new ContentSource { Title = source.Title!, Url = source.Url, Note = source.Note, SortOrder = order++ });
        }
    }

    /// <summary>
    /// فایل‌ها: تنظیم پرچم دانلود، برداشتن فایل‌های انتخاب‌شده، و افزودن فایل یا لینک تازه
    /// (فایل اصلی و پیش‌نمایش هرکدام یکی است و جایگزین قبلی می‌شود). کلید فایل‌های محلیِ برداشته‌شده در keysToDelete می‌آید.
    /// </summary>
    private static void ApplyFiles(ContentItem entity, ContentSaveRequest request, StoredFile? newFile, string? externalUrl, List<string> keysToDelete)
    {
        foreach (var setting in request.FileSettings)
        {
            var file = entity.Files.FirstOrDefault(f => f.Id == setting.Id);
            if (file is not null && file.StorageType != StorageType.External) file.IsDownloadable = setting.IsDownloadable;
        }

        foreach (var removeId in request.RemoveFileIds.Distinct())
        {
            var file = entity.Files.FirstOrDefault(f => f.Id == removeId);
            if (file is not null) RemoveFile(entity, file, keysToDelete);
        }

        var nextOrder = entity.Files.Select(f => f.SortOrder).DefaultIfEmpty(0).Max() + 1;

        if (newFile is not null)
        {
            ReplaceSingle(entity, request.NewFileKind, keysToDelete);

            entity.Files.Add(new ContentFile
            {
                Kind = request.NewFileKind,
                StorageType = StorageType.Local,
                StorageKey = newFile.Key,
                OriginalFileName = newFile.OriginalFileName,
                MimeType = newFile.MimeType,
                SizeBytes = newFile.SizeBytes,
                IsDownloadable = request.NewFileKind != FileKind.Preview,
                SortOrder = nextOrder++
            });
        }

        if (externalUrl is not null)
        {
            ReplaceSingle(entity, request.ExternalKind, keysToDelete);

            entity.Files.Add(new ContentFile
            {
                Kind = request.ExternalKind,
                StorageType = StorageType.External,
                ExternalUrl = externalUrl,
                OriginalFileName = ExternalLinkRules.HostOf(externalUrl) ?? "link",
                MimeType = "text/html",
                SizeBytes = null,
                IsDownloadable = false, // فایل خارجی دانلود از سایت ندارد (۳.۶)
                SortOrder = nextOrder
            });
        }
    }

    /// <summary>برای فایل اصلی و پیش‌نمایش (که یکی‌اند) فایل قبلی را برمی‌دارد؛ پیوست‌ها انباشته می‌شوند.</summary>
    private static void ReplaceSingle(ContentItem entity, FileKind kind, List<string> keysToDelete)
    {
        if (kind == FileKind.Attachment) return;

        foreach (var existing in entity.Files.Where(f => f.Kind == kind).ToList()) RemoveFile(entity, existing, keysToDelete);
    }

    private static void RemoveFile(ContentItem entity, ContentFile file, List<string> keysToDelete)
    {
        entity.Files.Remove(file);
        if (file.StorageType == StorageType.Local && !string.IsNullOrEmpty(file.StorageKey)) keysToDelete.Add(file.StorageKey);
    }

    /// <summary>
    /// مجموعه‌ی پیوندها (موضوع، برچسب، شخصیت، رده‌ی هدف) را با شناسه‌های جدید هم‌گام می‌کند:
    /// پیوندهای حذف‌شده برداشته و تازه‌ها افزوده می‌شوند؛ بقیه دست‌نخورده می‌مانند.
    /// </summary>
    private static void SyncLinks<TLink>(List<TLink> links, IReadOnlyCollection<int> wantedIds, Func<TLink, int> idOf, Func<int, TLink> create)
    {
        links.RemoveAll(link => !wantedIds.Contains(idOf(link)));

        var existing = links.Select(idOf).ToHashSet();
        foreach (var id in wantedIds)
        {
            if (existing.Add(id)) links.Add(create(id));
        }
    }

    private async Task DeleteKeysAsync(IEnumerable<string> keys)
    {
        foreach (var key in keys)
        {
            try
            {
                await storage.DeleteAsync(key);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                // پاک‌کردن فایل بهترین‌تلاش است و عملیات اصلی را خراب نمی‌کند
                logger.LogWarning(ex, "Could not delete stored file {Key}", key);
            }
        }
    }
}
