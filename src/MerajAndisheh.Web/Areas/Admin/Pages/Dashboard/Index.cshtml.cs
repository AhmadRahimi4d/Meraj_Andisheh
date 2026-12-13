using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Dashboard;

/// <summary>
/// داشبورد آمار پایه (کلید dashboard.view، مرحله‌ی ۱۹): بازدیدکننده‌ی یکتا، بازدید شمرده‌شده، میانگین، دانلود،
/// جدول روزانه و هفتگی و ۱۰ محتوای پربازدید و پردانلود. بازه از نشانی می‌آید (range=7|30|90|all|custom و from/to شمسی).
/// </summary>
[Authorize(Policy = PermissionKeys.Dashboard)]
public class IndexModel(IDashboardService dashboard, IClock clock) : PageModel
{
    /// <summary>7، 30، 90، all یا custom؛ خالی = ۳۰ روز اخیر.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Range { get; set; }

    /// <summary>شروع بازه‌ی دلخواه (شمسی).</summary>
    [BindProperty(SupportsGet = true)]
    public string? From { get; set; }

    /// <summary>پایان بازه‌ی دلخواه (شمسی).</summary>
    [BindProperty(SupportsGet = true)]
    public string? To { get; set; }

    public DashboardData Data { get; private set; } = null!;

    /// <summary>خطای بازه‌ی دلخواه؛ در این حالت ۳۰ روز اخیر نمایش داده می‌شود.</summary>
    public DashboardRangeError? RangeError { get; private set; }

    /// <summary>کلید زبانه‌ی فعال: 7، 30، 90، all یا custom.</summary>
    public string ActiveKind => Data.Range.Kind;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var resolved = DashboardRangeRules.Resolve(Range, From, To, clock.UtcNow);

        RangeError = resolved.Error;
        Data = await dashboard.GetAsync(resolved.Range, cancellationToken);
    }
}
