using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.AgeGate;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MerajAndisheh.Web.Pages;

/// <summary>
/// صفحه‌ی اصلی (مرحله‌ی ۱۸): اسلایدر و قفسه‌ها. اسلایدها و ترتیب محتوای قفسه‌ها بر اساس رده‌ی سنی بیننده است
/// (کودک: فیلتر سخت؛ بقیه: اولویت‌بندی سه‌گروهی ۳.۲). قفسه‌ی خالی نمایش داده نمی‌شود.
/// </summary>
public class IndexModel(IHomePageService home, IAgeContextAccessor ageContexts, ITopicCatalog topicCatalog) : PageModel
{
    public HomePageView View { get; private set; } = new([], []);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var age = await ageContexts.GetAsync(HttpContext);
        var ageGroup = age.Current ?? AgeGroupDefaults.Neutral;
        var topics = await topicCatalog.GetTreeAsync(cancellationToken);

        View = await home.GetAsync(ageGroup, topics, cancellationToken);
    }
}
