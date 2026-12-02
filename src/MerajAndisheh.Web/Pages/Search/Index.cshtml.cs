using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Web.AgeGate;
using MerajAndisheh.Web.Browsing;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Pages.Search;

/// <summary>نتایج جستجو (/search) — همان شبکه‌ی بانک محتوا با عبارت جستجو (مرحله‌ی ۱۲).</summary>
public class IndexModel(
    IAgeContextAccessor ageContexts,
    ITopicCatalog topicCatalog,
    IContentSearchService search,
    IStringLocalizer<SharedResource> localizer) : ContentBrowsePageModel(ageContexts, topicCatalog, search, localizer)
{
    public override string BasePath => "/search";

    public override string TitleKey => "Browse.SearchTitle";
}
