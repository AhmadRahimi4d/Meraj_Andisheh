using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Web.AgeGate;
using MerajAndisheh.Web.Browsing;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Pages.Content;

/// <summary>بانک محتوا و درختواره (/content) — مرحله‌ی ۱۲.</summary>
public class IndexModel(
    IAgeContextAccessor ageContexts,
    ITopicCatalog topicCatalog,
    IContentSearchService search,
    IStringLocalizer<SharedResource> localizer) : ContentBrowsePageModel(ageContexts, topicCatalog, search, localizer)
{
    public override string BasePath => "/content";

    public override string TitleKey => "Browse.Title";
}
