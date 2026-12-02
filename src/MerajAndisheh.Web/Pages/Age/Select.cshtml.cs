using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Web.AgeGate;
using MerajAndisheh.Web.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Web.Pages.Age;

/// <summary>
/// انتخاب یا تغییر رده‌ی سنی (دروازه‌ی سن و منوی هدر). فقط POST؛ کوکی ma_age را سمت سرور می‌نویسد
/// تا صفحه‌ی بعد بدون پرش با تم درست رندر شود. کاربر واردشده: رده در پروفایلش هم ذخیره می‌شود (پروفایل غالب است).
/// «رد شدن» رده‌ی بزرگسال را در کوکی می‌گذارد و پروفایل را عوض نمی‌کند.
/// </summary>
public class SelectModel(IAgeGroupCatalog catalog, AppDbContext db) : PageModel
{
    public IActionResult OnGet() => LocalRedirect("/");

    public async Task<IActionResult> OnPostAsync(string? ageGroupKey, string? skip, string? returnUrl, CancellationToken cancellationToken)
    {
        var groups = await catalog.GetActiveAsync(cancellationToken);
        var skipped = !string.IsNullOrEmpty(skip);

        var chosen = skipped
            ? AgeSelectionRules.DefaultGroup(groups)
            : AgeSelectionRules.FindByKey(ageGroupKey, groups);

        if (chosen is not null)
        {
            AgeCookie.Write(Response, chosen.Key, Request.IsHttps);

            if (!skipped && User.GetUserId() is int userId)
            {
                await db.Users
                    .Where(u => u.Id == userId)
                    .ExecuteUpdateAsync(s => s.SetProperty(u => u.AgeGroupId, (int?)chosen.Id), cancellationToken);
            }
        }

        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }
}
