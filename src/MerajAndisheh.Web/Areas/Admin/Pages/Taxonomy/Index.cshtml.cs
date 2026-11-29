using MerajAndisheh.Core.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Taxonomy;

/// <summary>صفحه‌ی اول بخش طبقه‌بندی: لینک به پنج بخش (کلید taxonomy.manage).</summary>
[Authorize(Policy = PermissionKeys.Taxonomy)]
public class IndexModel : PageModel
{
    public void OnGet()
    {
    }
}
