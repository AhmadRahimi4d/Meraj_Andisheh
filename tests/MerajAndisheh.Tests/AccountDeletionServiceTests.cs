using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۵: حذف حساب با قاعده‌ی ۶.۷ (لایک و علاقه‌مندی پاک، رویدادهای آمار با UserId خالی، شمارنده‌ی لایک درست).</summary>
public class AccountDeletionServiceTests
{
    private static readonly DateTime T0 = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required AppDbContext Db { get; init; }
        public required AccountDeletionService Service { get; init; }
        public required int Creator { get; init; }
        public required int Member { get; init; }
        public required int OtherMember { get; init; }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            Database.Dispose();
        }
    }

    private static async Task<Fixture> CreateAsync()
    {
        var database = new SqliteTestDatabase();
        var db = database.CreateContext();
        await TaxonomyTestData.SeedAgeGroupsAsync(db);
        var creator = await TaxonomyTestData.AddCreatorAsync(db);

        return new Fixture
        {
            Database = database,
            Db = db,
            Service = new AccountDeletionService(db, NullLogger<AccountDeletionService>.Instance),
            Creator = creator,
            Member = await ContentReactionServiceTests.AddUserAsync(db, "member"),
            OtherMember = await ContentReactionServiceTests.AddUserAsync(db, "other")
        };
    }

    private static async Task AssignRoleAsync(AppDbContext db, int userId, string roleName)
    {
        var role = new AppRole(roleName) { NormalizedName = roleName.ToUpperInvariant() };
        db.Roles.Add(role);
        await db.SaveChangesAsync();
        db.UserRoles.Add(new IdentityUserRole<int> { UserId = userId, RoleId = role.Id });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Member_IsDeleted_WithLikesAndBookmarks_AndCountersAreCorrected()
    {
        await using var f = await CreateAsync();
        var one = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "one", "یک", ContentFormat.Article, T0);
        var two = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "two", "دو", ContentFormat.Article, T0);

        f.Db.Likes.AddRange(
            new Like { UserId = f.Member, ContentId = one.Id, CreatedAt = T0 },
            new Like { UserId = f.Member, ContentId = two.Id, CreatedAt = T0 },
            new Like { UserId = f.OtherMember, ContentId = one.Id, CreatedAt = T0 });
        f.Db.Bookmarks.Add(new Bookmark { UserId = f.Member, ContentId = one.Id, CreatedAt = T0 });
        await f.Db.SaveChangesAsync();
        await f.Db.ContentItems.Where(c => c.Id == one.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.LikeCount, 2));
        await f.Db.ContentItems.Where(c => c.Id == two.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.LikeCount, 1));

        var result = await f.Service.DeleteAsync(f.Member);

        Assert.Equal(AccountDeletionResult.Deleted, result);
        Assert.False(await f.Db.Users.AnyAsync(u => u.Id == f.Member));
        Assert.True(await f.Db.Users.AnyAsync(u => u.Id == f.OtherMember));
        Assert.Empty(await f.Db.Bookmarks.ToListAsync());

        var remaining = await f.Db.Likes.SingleAsync();
        Assert.Equal(f.OtherMember, remaining.UserId);

        var counts = await f.Db.ContentItems.AsNoTracking().ToDictionaryAsync(c => c.Slug, c => c.LikeCount);
        Assert.Equal(1, counts["one"]);
        Assert.Equal(0, counts["two"]);
    }

    [Fact]
    public async Task ViewAndDownloadEvents_Stay_WithoutTheUser()
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "one", "یک", ContentFormat.Article, T0);
        f.Db.ViewEvents.Add(new ViewEvent { ContentId = content.Id, UserId = f.Member, VisitorId = Guid.NewGuid(), OccurredAt = T0, IsCounted = true });
        f.Db.DownloadEvents.Add(new DownloadEvent { Kind = DownloadKind.File, ContentId = content.Id, UserId = f.Member, OccurredAt = T0 });
        await f.Db.SaveChangesAsync();

        Assert.Equal(AccountDeletionResult.Deleted, await f.Service.DeleteAsync(f.Member));

        var view = await f.Db.ViewEvents.AsNoTracking().SingleAsync();
        var download = await f.Db.DownloadEvents.AsNoTracking().SingleAsync();
        Assert.Null(view.UserId);
        Assert.Null(download.UserId);
        Assert.True(view.IsCounted);
    }

    [Fact]
    public async Task Comments_Stay_AndReportsOfTheUser_KeepWithoutTheUser()
    {
        await using var f = await CreateAsync();
        var content = await BrowseTestData.AddContentAsync(f.Db, f.Creator, "one", "یک", ContentFormat.Article, T0);
        var comment = new Comment { ContentId = content.Id, UserId = f.Member, Body = "ماندگار", Status = CommentStatus.Published, CreatedAt = T0 };
        var other = new Comment { ContentId = content.Id, UserId = f.OtherMember, Body = "نظر دیگری", Status = CommentStatus.Published, CreatedAt = T0 };
        f.Db.Comments.AddRange(comment, other);
        await f.Db.SaveChangesAsync();
        f.Db.CommentReports.Add(new CommentReport { CommentId = other.Id, UserId = f.Member, Reason = "x", CreatedAt = T0 });
        await f.Db.SaveChangesAsync();

        Assert.Equal(AccountDeletionResult.Deleted, await f.Service.DeleteAsync(f.Member));

        var kept = await f.Db.Comments.AsNoTracking().SingleAsync(c => c.Id == comment.Id);
        Assert.Null(kept.UserId);
        Assert.Equal("ماندگار", kept.Body);

        var report = await f.Db.CommentReports.AsNoTracking().SingleAsync();
        Assert.Null(report.UserId);
        Assert.Equal(other.Id, report.CommentId);
    }

    [Fact]
    public async Task UnknownUser_IsNotFound() => Assert.Equal(AccountDeletionResult.NotFound, await (await CreateAsync()).Service.DeleteAsync(9999));

    [Theory]
    [InlineData(RoleNames.Staff)]
    [InlineData(RoleNames.SuperAdmin)]
    public async Task StaffAndSuperAdmin_AreNotDeletedHere(string role)
    {
        await using var f = await CreateAsync();
        await AssignRoleAsync(f.Db, f.Member, role);

        Assert.Equal(AccountDeletionResult.NotAllowed, await f.Service.DeleteAsync(f.Member));
        Assert.True(await f.Db.Users.AnyAsync(u => u.Id == f.Member));
    }

    [Fact]
    public async Task MemberRole_IsStillDeletable()
    {
        await using var f = await CreateAsync();
        await AssignRoleAsync(f.Db, f.Member, RoleNames.Member);

        Assert.Equal(AccountDeletionResult.Deleted, await f.Service.DeleteAsync(f.Member));
        Assert.Empty(await f.Db.UserRoles.Where(ur => ur.UserId == f.Member).ToListAsync());
    }
}
