using MerajAndisheh.Core.Services;
using Microsoft.Extensions.Localization;

namespace MerajAndisheh.Web.Models.Admin;

/// <summary>تبدیل مشکل‌های خروجی هوش مصنوعی به متن فارسی از resx (کلید: Panel.SmartImport.Issue.{کد}؛ {0} مقدار مربوط).</summary>
public static class SmartImportIssueMessages
{
    public static string For(IStringLocalizer localizer, SmartImportIssue issue)
        => localizer["Panel.SmartImport.Issue." + issue.Code, issue.Argument ?? string.Empty].Value;
}
