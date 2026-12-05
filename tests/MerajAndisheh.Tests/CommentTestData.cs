using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Identity;

namespace MerajAndisheh.Tests;

/// <summary>داده‌ی مشترک تست‌های نظرات: کاربر عضو با رده‌ی سنی دلخواه در پروفایل.</summary>
public static class CommentTestData
{
    public static async Task<int> AddUserAsync(AppDbContext db, string name, int? ageGroupId)
    {
        var user = new AppUser
        {
            UserName = name + "@example.com",
            NormalizedUserName = (name + "@example.com").ToUpperInvariant(),
            DisplayName = name,
            AgeGroupId = ageGroupId,
            CreatedAt = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc)
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }
}
