using MerajAndisheh.Core.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MerajAndisheh.Web.Modules;

/// <summary>
/// ماژول اختیاری خاموش ← همه‌ی نشانی‌های آن صفحه ۴۰۴ می‌دهند (بخش ۵.۳ سند). روی مدل صفحه گذاشته می‌شود:
/// [RequireFeature(FeatureKeys.Comments)]. بعد از مجوز دسترسی اجرا می‌شود؛ پس ورودنکرده اول به ورود می‌رود.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class RequireFeatureAttribute(string featureKey) : Attribute, IAsyncPageFilter
{
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var gate = context.HttpContext.RequestServices.GetRequiredService<IFeatureGate>();

        if (!await gate.IsEnabledAsync(featureKey, context.HttpContext.RequestAborted))
        {
            context.Result = new NotFoundResult();
            return;
        }

        await next();
    }
}
