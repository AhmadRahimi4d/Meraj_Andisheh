using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Enums;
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
    IContentReactionService reactions,
    ICommentService comments,
    IFeatureGate features,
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

    /// <summary>لایک و علاقه‌مندیِ این بازدیدکننده + شمارنده‌ی لایک (مرحله‌ی ۱۵).</summary>
    public ReactionState Reactions { get; private set; } = new(false, false, 0);

    /// <summary>ماژول نظرات روشن است؟ (خاموش: فرم و فهرست نیست و ثبت نظر ۴۰۴ می‌دهد.)</summary>
    public bool CommentsEnabled { get; private set; }

    public IReadOnlyList<CommentView> Comments { get; private set; } = [];
    public int CommentMaxLength { get; private set; } = CommentRules.DefaultMaxLength;

    /// <summary>مدیر نظارت (یا مدیر کل): نظرهای در انتظار همه را هم می‌بیند.</summary>
    public bool CanModerateComments { get; private set; }

    /// <summary>پیام‌های (کلید resx) پس از ثبت نظر یا گزارش، و متن نوشته‌شده‌ی کاربر وقتی خطا گرفته است.</summary>
    public string? CommentNoticeKey { get; private set; }
    public string? CommentErrorKey { get; private set; }
    public string? CommentDraft { get; private set; }

    /// <summary>صفحه‌ی ورود با بازگشت به همین محتوا.</summary>
    public string LoginUrl { get; private set; } = string.Empty;

    public string CanonicalUrl { get; private set; } = string.Empty;
    public string? ImageUrl { get; private set; }

    public Task<IActionResult> OnGetAsync(string slug, CancellationToken cancellationToken)
        => LoadAsync(slug, trackView: true, cancellationToken);

    private async Task<IActionResult> LoadAsync(string slug, bool trackView, CancellationToken cancellationToken)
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

        Reactions = await reactions.GetStateAsync(User.GetUserId(), content.Id, cancellationToken);

        CommentsEnabled = await features.IsEnabledAsync(FeatureKeys.Comments, cancellationToken);
        if (CommentsEnabled)
        {
            CommentMaxLength = await comments.GetMaxLengthAsync(cancellationToken);
            CanModerateComments = User.IsSuperAdmin() || (User.IsInRole(RoleNames.Staff) && User.GetPermissions().Contains(PermissionKeys.Comments));
            Comments = await comments.GetForContentAsync(content.Id, User.GetUserId(), CanModerateComments, cancellationToken);
            CommentNoticeKey = TempData["CommentNotice"] as string;
        }

        Related = await details.GetRelatedAsync(content.Id, content.TopicIds, ageGroup, ContentDetailLimits.RelatedMax, cancellationToken);

        var origin = $"{Request.Scheme}://{Request.Host}";
        CanonicalUrl = origin + "/content/" + Uri.EscapeDataString(content.Slug);
        var thumbnail = StorageKeyRules.PublicUrlFor(content.ThumbnailKey);
        ImageUrl = thumbnail is null ? null : origin + thumbnail;

        if (trackView && HttpMethods.IsGet(Request.Method))
        {
            await TrackViewAsync(content, tree, age, cancellationToken);
        }

        return Page();
    }

    /// <summary>
    /// ثبت نظر (مرحله‌ی ۱۶). ماژول خاموش ← ۴۰۴. موفق: بازگشت به همین صفحه با پیام (نظر کودک «در انتظار تأیید» است)؛
    /// ناموفق: همان صفحه با پیام خطا و متن نوشته‌شده‌ی کاربر.
    /// </summary>
    public async Task<IActionResult> OnPostCommentAsync(string slug, string? body, CancellationToken cancellationToken)
    {
        if (!await features.IsEnabledAsync(FeatureKeys.Comments, cancellationToken)) return NotFound();

        var userId = User.GetUserId();
        if (userId is null) return Challenge();

        var age = await ageContexts.GetAsync(HttpContext);
        var result = await comments.PostAsync(userId.Value, slug, body, age.Current ?? AgeGroupDefaults.Neutral, cancellationToken);

        switch (result.Status)
        {
            case CommentPostStatus.ContentNotFound:
                return NotFound();

            case CommentPostStatus.UserNotFound:
                return Challenge();

            case CommentPostStatus.Created:
                TempData["CommentNotice"] = result.CommentStatus == CommentStatus.Pending ? "Comments.Notice.Pending" : "Comments.Notice.Published";
                return LocalRedirect(CommentsUrl(slug));
        }

        CommentErrorKey = result.Status switch
        {
            CommentPostStatus.Empty => "Comments.Error.Empty",
            CommentPostStatus.TooLong => "Comments.Error.TooLong",
            CommentPostStatus.HasLink => "Comments.Error.HasLink",
            _ => "Comments.Error.RateLimit"
        };
        CommentDraft = body;

        return await LoadAsync(slug, trackView: false, cancellationToken);
    }

    /// <summary>گزارش یک نظر (دکمه‌ی «گزارش»).</summary>
    public async Task<IActionResult> OnPostReportCommentAsync(string slug, int commentId, string? reason, CancellationToken cancellationToken)
    {
        if (!await features.IsEnabledAsync(FeatureKeys.Comments, cancellationToken)) return NotFound();

        var userId = User.GetUserId();
        if (userId is null) return Challenge();

        var reported = await comments.ReportAsync(userId.Value, commentId, reason, cancellationToken);
        TempData["CommentNotice"] = reported ? "Comments.Notice.Reported" : "Comments.Error.Report";

        return LocalRedirect(CommentsUrl(slug));
    }

    private static string CommentsUrl(string slug) => "/content/" + Uri.EscapeDataString(slug) + "#comments";

    /// <summary>لایک (فرم POST؛ با fetch جواب JSON می‌گیرد، بدون جاوااسکریپت به همین صفحه برمی‌گردد).</summary>
    public Task<IActionResult> OnPostLikeAsync(string slug, CancellationToken cancellationToken) => ReactAsync(slug, like: true, cancellationToken);

    /// <summary>علاقه‌مندی (همان رفتار لایک).</summary>
    public Task<IActionResult> OnPostBookmarkAsync(string slug, CancellationToken cancellationToken) => ReactAsync(slug, like: false, cancellationToken);

    private async Task<IActionResult> ReactAsync(string slug, bool like, CancellationToken cancellationToken)
    {
        var ajax = Request.Headers["X-Requested-With"] == "fetch";

        var userId = User.GetUserId();
        if (userId is null) return ajax ? Unauthorized() : Challenge();

        var age = await ageContexts.GetAsync(HttpContext);
        var ageGroup = age.Current ?? AgeGroupDefaults.Neutral;

        object payload;
        if (like)
        {
            var result = await reactions.ToggleLikeAsync(userId.Value, slug, ageGroup, cancellationToken);
            if (result is null) return NotFound();

            payload = new { on = result.IsOn, count = result.LikeCount, countText = PersianDate.ToPersianDigits(result.LikeCount.ToString()) };
        }
        else
        {
            var on = await reactions.ToggleBookmarkAsync(userId.Value, slug, ageGroup, cancellationToken);
            if (on is null) return NotFound();

            payload = new { on = on.Value };
        }

        return ajax ? new JsonResult(payload) : RedirectToPage(new { slug });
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
