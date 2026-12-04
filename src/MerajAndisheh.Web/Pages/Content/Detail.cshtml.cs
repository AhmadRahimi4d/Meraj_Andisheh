using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.AgeGate;
using MerajAndisheh.Web.Identity;
using MerajAndisheh.Web.Visitors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MerajAndisheh.Web.Pages.Content;

/// <summary>
/// صفحه‌ی جزئیات محتوا و پخش‌کننده (/content/{slug}) — مرحله‌ی ۱۳.
/// محتوای ناموجود، پیش‌نویس، بایگانی‌شده یا غیرمجاز برای رده‌ی سنی (کودک) همه ۴۰۴ می‌دهند.
/// بازدید فقط با GET و فقط برای محتوای نمایش‌داده‌شده ثبت می‌شود؛ خطای ثبت بازدید هرگز صفحه را خراب نمی‌کند.
/// </summary>
public class DetailModel(
    IAgeContextAccessor ageContexts,
    ITopicCatalog topicCatalog,
    IContentDetailService details,
    IViewTracker viewTracker,
    IContentHtmlSanitizer sanitizer,
    ILogger<DetailModel> logger) : PageModel
{
    public ContentDetail Item { get; private set; } = null!;
    public PlayerPlan Player { get; private set; } = PlayerPlan.None;

    /// <summary>متن مقاله (دوباره پاک‌سازی‌شده)، یا null اگر متنی نباشد.</summary>
    public string? SafeBody { get; private set; }

    /// <summary>فقط موضوعات فعال (لینک به فیلتر بانک محتوا باید کار کند).</summary>
    public IReadOnlyList<TopicNode> Topics { get; private set; } = [];

    public IReadOnlyList<ContentCardRow> Related { get; private set; } = [];

    /// <summary>فایل‌های دارای دکمه‌ی دانلود (فایل اصلی و پیوست‌های آپلودشده با پرچم قابل‌دانلود).</summary>
    public IReadOnlyList<ContentFileView> DownloadFiles { get; private set; } = [];

    /// <summary>کاربر ثبت‌نام‌شده؟ فقط او می‌تواند دانلود کند؛ بقیه به صفحه‌ی ورود می‌روند.</summary>
    public bool IsMember { get; private set; }

    /// <summary>صفحه‌ی ورود با بازگشت به همین محتوا.</summary>
    public string LoginUrl { get; private set; } = string.Empty;

    public string CanonicalUrl { get; private set; } = string.Empty;
    public string? ImageUrl { get; private set; }

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken cancellationToken)
    {
        var age = await ageContexts.GetAsync(HttpContext);
        var ageGroup = age.Current ?? AgeGroupDefaults.Neutral;

        var content = await details.GetBySlugAsync(slug, ageGroup, cancellationToken);
        if (content is null) return NotFound();

        var tree = await topicCatalog.GetTreeAsync(cancellationToken);

        Item = content;
        Player = ContentPlayerPlanner.Plan(content.Files);

        var body = sanitizer.Sanitize(content.Body);
        SafeBody = string.IsNullOrWhiteSpace(body) ? null : body;

        Topics = content.TopicIds
            .Select(tree.Find)
            .OfType<TopicNode>()
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Id)
            .ToList();

        DownloadFiles = DownloadRules.DownloadableFiles(content.Files);
        IsMember = User.GetUserId() is not null;
        LoginUrl = "/account/login?returnUrl=" + Uri.EscapeDataString("/content/" + Uri.EscapeDataString(content.Slug));

        Related = await details.GetRelatedAsync(content.Id, content.TopicIds, ageGroup, ContentDetailLimits.RelatedMax, cancellationToken);

        var origin = $"{Request.Scheme}://{Request.Host}";
        CanonicalUrl = origin + "/content/" + Uri.EscapeDataString(content.Slug);
        var thumbnail = StorageKeyRules.PublicUrlFor(content.ThumbnailKey);
        ImageUrl = thumbnail is null ? null : origin + thumbnail;

        if (HttpMethods.IsGet(Request.Method))
        {
            await TrackViewAsync(content, tree, age, cancellationToken);
        }

        return Page();
    }

    private async Task TrackViewAsync(ContentDetail content, TopicTree tree, AgeContext age, CancellationToken cancellationToken)
    {
        try
        {
            var request = new ViewTrackRequest(
                content.Id,
                VisitorCookie.GetOrCreate(HttpContext),
                User.GetUserId(),
                age.Current?.Id,
                PrimaryTopicRules.RootOf(content.TopicIds, tree),
                Request.Headers.UserAgent.ToString());

            await viewTracker.TrackAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not record the view of content {ContentId}", content.Id);
        }
    }
}
