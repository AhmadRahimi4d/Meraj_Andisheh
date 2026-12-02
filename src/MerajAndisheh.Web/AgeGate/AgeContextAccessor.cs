using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Web.Identity;
using Microsoft.EntityFrameworkCore;

namespace MerajAndisheh.Web.AgeGate;

/// <summary>
/// رده‌ی سنی مؤثر را با AgeSelectionRules تعیین می‌کند: پروفایل (برای کاربر واردشده) ← کوکی ma_age ← پیش‌فرض.
/// نتیجه در HttpContext.Items نگه داشته می‌شود تا Layout، تم و بقیه یک بار حساب کنند.
/// فقط وقتی صدا زده می‌شود که صفحه‌ای رندر شود؛ پس فایل‌های ایستا هزینه‌ی دیتابیس ندارند.
/// </summary>
public sealed class AgeContextAccessor(
    IAgeGroupCatalog catalog,
    AppDbContext db,
    ILogger<AgeContextAccessor> logger) : IAgeContextAccessor
{
    private const string ItemsKey = "ma:age-context";

    public async Task<AgeContext> GetAsync(HttpContext httpContext)
    {
        if (httpContext.Items.TryGetValue(ItemsKey, out var existing) && existing is AgeContext cached)
        {
            return cached;
        }

        var cancellationToken = httpContext.RequestAborted;
        var groups = await catalog.GetActiveAsync(cancellationToken);

        var userId = httpContext.User.GetUserId();
        int? profileAgeGroupId = null;
        if (userId is int id)
        {
            profileAgeGroupId = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == id)
                .Select(u => u.AgeGroupId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var selection = AgeSelectionRules.Resolve(profileAgeGroupId, AgeCookie.Read(httpContext.Request), groups);

        // پروفایل رده ندارد ولی کوکی معتبر است ← رده‌ی کوکی در پروفایل ذخیره می‌شود (یک بار؛ بعد از آن پروفایل غالب است)
        if (userId is int uid && profileAgeGroupId is null && selection.HasChosen && selection.Group is not null)
        {
            await SaveToProfileAsync(uid, selection.Group.Id, cancellationToken);
        }

        var context = new AgeContext(groups, selection.Group, selection.HasChosen);
        httpContext.Items[ItemsKey] = context;
        return context;
    }

    private async Task SaveToProfileAsync(int userId, int ageGroupId, CancellationToken cancellationToken)
    {
        try
        {
            await db.Users
                .Where(u => u.Id == userId && u.AgeGroupId == null)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.AgeGroupId, (int?)ageGroupId), cancellationToken);
        }
        catch (Exception ex)
        {
            // ذخیره‌ی پروفایل ضروری نیست؛ رده‌ی کوکی همچنان اعمال می‌شود
            logger.LogWarning(ex, "Could not save age group {AgeGroupId} to profile of user {UserId}", ageGroupId, userId);
        }
    }
}
