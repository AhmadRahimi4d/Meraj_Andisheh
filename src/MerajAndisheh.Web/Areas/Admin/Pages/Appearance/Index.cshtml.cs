using MerajAndisheh.Core.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MerajAndisheh.Web.Areas.Admin.Pages.Appearance;

/// <summary>صفحه‌ی آغاز بخش «ظاهر و جانمایی» (کلید layout.manage): پیوند به اسلایدر، قفسه‌ها و صفحه‌های ثابت.</summary>
[Authorize(Policy = PermissionKeys.Layout)]
public class IndexModel : PageModel
{
    public void OnGet()
    {
    }
}
