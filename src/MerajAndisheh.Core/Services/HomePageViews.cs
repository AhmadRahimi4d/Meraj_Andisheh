using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>یک اسلاید آماده‌ی نمایش (نشانی تصویر عمومی و لینک اختیاری).</summary>
public sealed record HeroSlideView(int Id, string Title, string? Subtitle, string ImageUrl, string? LinkUrl);

/// <summary>یک قفسه‌ی دارای محتوا (قفسه‌ی خالی هرگز به صفحه نمی‌رسد).</summary>
public sealed record HomeShelfView(int Id, string Title, HomeShelfType Type, int? TopicId, IReadOnlyList<ContentCardRow> Items);

public sealed record HomePageView(IReadOnlyList<HeroSlideView> Slides, IReadOnlyList<HomeShelfView> Shelves);

public sealed record StaticPageLink(string Slug, string Title);

public sealed record StaticPageView(string Slug, string Title, string Body);
