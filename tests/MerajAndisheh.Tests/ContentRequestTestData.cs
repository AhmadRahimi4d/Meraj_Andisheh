using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Infrastructure.Data;

namespace MerajAndisheh.Tests;

/// <summary>داده‌ی مشترک تست‌های درخواست محتوا (مرحله‌ی ۱۷): افزودن مستقیم یک درخواست به دیتابیس.</summary>
public static class ContentRequestTestData
{
    public static async Task<ContentRequest> AddRequestAsync(
        AppDbContext db,
        int? userId,
        string title,
        ContentRequestStatus status = ContentRequestStatus.Submitted,
        DateTime? createdAt = null,
        string? note = null,
        int? linkedContentId = null)
    {
        var when = createdAt ?? new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
        var request = new ContentRequest
        {
            UserId = userId,
            Title = title,
            Description = "توضیح " + title,
            Status = status,
            AdminNote = note,
            LinkedContentId = linkedContentId,
            CreatedAt = when,
            UpdatedAt = when
        };

        db.ContentRequests.Add(request);
        await db.SaveChangesAsync();
        return request;
    }
}
