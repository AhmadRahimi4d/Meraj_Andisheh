using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Media;
using MerajAndisheh.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Content;

/// <summary>
/// فرم ساخت و ویرایش محتوا (کلید content.manage) با پنج تب: اطلاعات، فایل‌ها، منابع، طبقه‌بندی و مخاطب.
/// «ذخیره‌ی پیش‌نویس» همه‌ی تب‌ها را با هم ذخیره می‌کند؛ «انتشار» اول ذخیره می‌کند و بعد شرط‌های ۳.۳ را می‌سنجد
/// و اگر ناقص باشد همه‌ی شرط‌های ناقص را به فارسی نشان می‌دهد (محتوا پیش‌نویس می‌ماند).
/// </summary>
[Authorize(Policy = PermissionKeys.Content)]
[RequestSizeLimit(UploadHttpLimits.MaxRequestBytes)]
[RequestFormLimits(MultipartBodyLengthLimit = UploadHttpLimits.MaxRequestBytes)]
public class EditModel(
    ContentAdminService content,
    ContentOptionsService optionsService,
    IStringLocalizer<SharedResource> L) : PageModel
{
    /// <summary>خالی = محتوای جدید. از مسیر صفحه می‌آید.</summary>
    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    [BindProperty]
    public ContentInput Input { get; set; } = new();

    /// <summary>تصویر شاخص تازه (اختیاری).</summary>
    [BindProperty]
    public IFormFile? Thumbnail { get; set; }

    /// <summary>فایل تازه (اختیاری؛ در هر ذخیره حداکثر یک فایل و یک لینک).</summary>
    [BindProperty]
    public IFormFile? NewFile { get; set; }

    /// <summary>محتوای ذخیره‌شده (برای نمایش فایل‌ها، تصویر شاخص و وضعیت)؛ برای محتوای جدید خالی.</summary>
    public ContentEditModel? Existing { get; private set; }

    public ContentFormOptions Options { get; private set; } = new([], [], [], [], []);

    /// <summary>شرط‌های ناقص آخرین تلاش برای انتشار.</summary>
    public IReadOnlyList<PublishError> PublishErrors { get; private set; } = [];

    [TempData]
    public string? NoticeKey { get; set; }

    /// <summary>نام شرط‌های ناقص انتشار، جداشده با ویرگول (از ریدایرکت بعد از «انتشار»).</summary>
    [TempData]
    public string? PublishErrorsText { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (Id is not null)
        {
            Existing = await content.GetForEditAsync(Id.Value, cancellationToken);
            if (Existing is null) return NotFound();

            Input = ToInput(Existing);
        }

        Options = await optionsService.GetAsync(cancellationToken);
        PublishErrors = ParsePublishErrors(PublishErrorsText);
        PadSources();
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var result = await SaveCoreAsync(cancellationToken);
        if (!result.Succeeded) return await ShowSaveErrorAsync(result, cancellationToken);

        NoticeKey = "Panel.Content.Saved";
        return RedirectToPage(new { id = result.Id });
    }

    public async Task<IActionResult> OnPostPublishAsync(CancellationToken cancellationToken)
    {
        var result = await SaveCoreAsync(cancellationToken);
        if (!result.Succeeded) return await ShowSaveErrorAsync(result, cancellationToken);

        var savedId = result.Id!.Value;
        var outcome = await content.PublishAsync(savedId, User.GetUserId() ?? 0, cancellationToken);

        if (outcome.Succeeded)
        {
            NoticeKey = "Panel.Content.Published";
        }
        else if (outcome.Error is not null)
        {
            NoticeKey = "Panel.Content.Saved";
        }
        else
        {
            // ذخیره شد ولی انتشار ناقص است؛ بعد از ریدایرکت همه‌ی شرط‌های ناقص نشان داده می‌شود
            NoticeKey = "Panel.Content.SavedAsDraft";
            PublishErrorsText = string.Join(",", outcome.Errors);
        }

        return RedirectToPage(new { id = savedId });
    }

    private async Task<ContentSaveResult> SaveCoreAsync(CancellationToken cancellationToken)
    {
        Stream? thumbnailStream = null;
        Stream? fileStream = null;

        try
        {
            if (Thumbnail is { Length: > 0 }) thumbnailStream = Thumbnail.OpenReadStream();
            if (NewFile is { Length: > 0 }) fileStream = NewFile.OpenReadStream();

            var request = new ContentSaveRequest(
                Id,
                Input.Title,
                Input.Summary,
                Input.Format,
                Input.Body,
                Input.ImpactLevelId,
                Input.ReadWatchMinutes,
                Input.IsFeatured,
                thumbnailStream is null ? null : new ContentUploadInput(thumbnailStream, Thumbnail!.FileName),
                Input.Sources.Select(s => new ContentSourceInput(s.Title, s.Url, s.Note)).ToList(),
                Input.TopicIds,
                Input.TagIds,
                Input.PersonIds,
                Input.AgeGroupIds,
                Input.Files.Select(f => new ContentFileSetting(f.Id, f.IsDownloadable)).ToList(),
                Input.RemoveFileIds,
                fileStream is null ? null : new ContentUploadInput(fileStream, NewFile!.FileName),
                Input.NewFileKind,
                Input.ExternalUrl,
                Input.ExternalKind);

            return await content.SaveAsync(request, User.GetUserId() ?? 0, cancellationToken);
        }
        finally
        {
            if (thumbnailStream is not null) await thumbnailStream.DisposeAsync();
            if (fileStream is not null) await fileStream.DisposeAsync();
        }
    }

    /// <summary>خطای ذخیره را کنار فرم (با داده‌های وارد‌شده‌ی کاربر) نشان می‌دهد.</summary>
    private async Task<IActionResult> ShowSaveErrorAsync(ContentSaveResult result, CancellationToken cancellationToken)
    {
        ModelState.AddModelError(string.Empty, ContentErrorMessages.For(L, result));

        if (Id is not null) Existing = await content.GetForEditAsync(Id.Value, cancellationToken);
        Options = await optionsService.GetAsync(cancellationToken);
        PadSources();
        return Page();
    }

    private static ContentInput ToInput(ContentEditModel model) => new()
    {
        Title = model.Title,
        Summary = model.Summary,
        Format = model.Format,
        Body = model.Body,
        ImpactLevelId = model.ImpactLevelId,
        ReadWatchMinutes = model.ReadWatchMinutes,
        IsFeatured = model.IsFeatured,
        Files = model.Files.Select(f => new ContentFileFormInput { Id = f.Id, IsDownloadable = f.IsDownloadable }).ToList(),
        Sources = model.Sources.Select(s => new ContentSourceFormInput { Title = s.Title, Url = s.Url, Note = s.Note }).ToList(),
        TopicIds = model.TopicIds.ToList(),
        TagIds = model.TagIds.ToList(),
        PersonIds = model.PersonIds.ToList(),
        AgeGroupIds = model.AgeGroupIds.ToList()
    };

    /// <summary>همیشه دست‌کم دو ردیف خالیِ منبع در انتهای تب «منابع» هست (و حداقل سه ردیف).</summary>
    private void PadSources()
    {
        static bool IsBlank(ContentSourceFormInput s)
            => string.IsNullOrWhiteSpace(s.Title) && string.IsNullOrWhiteSpace(s.Url) && string.IsNullOrWhiteSpace(s.Note);

        var trailingBlank = 0;
        for (var i = Input.Sources.Count - 1; i >= 0 && IsBlank(Input.Sources[i]); i--) trailingBlank++;

        while (trailingBlank < 2 || Input.Sources.Count < 3)
        {
            Input.Sources.Add(new ContentSourceFormInput());
            trailingBlank++;
        }
    }

    private static IReadOnlyList<PublishError> ParsePublishErrors(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];

        var errors = new List<PublishError>();
        foreach (var part in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Enum.TryParse<PublishError>(part, out var error) && Enum.IsDefined(error)) errors.Add(error);
        }

        return errors;
    }
}
