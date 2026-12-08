using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۷: با حذف حساب، درخواست‌های محتوای کاربر می‌مانند و UserId خالی می‌شود (کلید خارجی Restrict است).</summary>
public class ContentRequestAccountDeletionTests
{
    [Fact]
    public async Task DeletingAnAccount_KeepsItsRequests_WithAnEmptyUserId_AndLeavesOthersAlone()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);
        await TaxonomyTestData.AddCreatorAsync(db);

        var member = await CommentTestData.AddUserAsync(db, "member", null);
        var other = await CommentTestData.AddUserAsync(db, "other", null);

        await ContentRequestTestData.AddRequestAsync(db, member, "درخواست من", ContentRequestStatus.InProgress, note: "یادداشت");
        await ContentRequestTestData.AddRequestAsync(db, other, "درخواست دیگری");

        var service = new AccountDeletionService(db, NullLogger<AccountDeletionService>.Instance);
        var result = await service.DeleteAsync(member);

        Assert.Equal(AccountDeletionResult.Deleted, result);
        Assert.False(await db.Users.AnyAsync(u => u.Id == member));

        var requests = await db.ContentRequests.AsNoTracking().OrderBy(r => r.Id).ToListAsync();
        Assert.Equal(2, requests.Count);

        Assert.Equal("درخواست من", requests[0].Title);
        Assert.Null(requests[0].UserId);
        Assert.Equal(ContentRequestStatus.InProgress, requests[0].Status);
        Assert.Equal("یادداشت", requests[0].AdminNote);

        Assert.Equal(other, requests[1].UserId);
    }
}
