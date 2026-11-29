using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Taxonomy;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مدیریت موضوعات از پنل (مرحله‌ی ۸): درخت، جابه‌جایی، حذف و غیرفعال‌سازی.</summary>
public class TopicAdminServiceTests
{
    private const int Actor = 1;

    private static TopicAdminService CreateService(MerajAndisheh.Infrastructure.Data.AppDbContext db)
        => new(db, NullLogger<TopicAdminService>.Instance);

    private static async Task<int> CreateAsync(TopicAdminService service, string name, int? parentId = null, int sortOrder = 0)
    {
        var result = await service.SaveAsync(new TopicSaveRequest(null, parentId, name, null, sortOrder, true), Actor);
        Assert.True(result.Succeeded);
        return result.Id!.Value;
    }

    [Fact]
    public async Task ThreeLevelTree_IsListedInOrder_WithDepths()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var history = await CreateAsync(service, "تاریخ", null, 1);
        var iran = await CreateAsync(service, "ایران معاصر", history, 1);
        await CreateAsync(service, "انقلاب", iran, 1);
        await CreateAsync(service, "رسانه", null, 2);

        var rows = await service.ListAsync();

        Assert.Equal(new[] { "تاریخ", "ایران معاصر", "انقلاب", "رسانه" }, rows.Select(r => r.Name));
        Assert.Equal(new[] { 0, 1, 2, 0 }, rows.Select(r => r.Depth));
        Assert.Equal(1, rows[0].ChildCount);
    }

    [Fact]
    public async Task MovingASubtreeToAnotherParent_Works()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var history = await CreateAsync(service, "تاریخ", null, 1);
        var media = await CreateAsync(service, "رسانه", null, 2);
        var iran = await CreateAsync(service, "ایران معاصر", history);
        var revolution = await CreateAsync(service, "انقلاب", iran);

        // زیرشاخه‌ی «ایران معاصر» (همراه «انقلاب») زیر «رسانه»
        var result = await service.SaveAsync(new TopicSaveRequest(iran, media, "ایران معاصر", null, 0, true), Actor);

        Assert.True(result.Succeeded);
        var rows = await service.ListAsync();
        Assert.Equal(media, rows.Single(r => r.Id == iran).ParentId);
        Assert.Equal(iran, rows.Single(r => r.Id == revolution).ParentId);
        Assert.Equal(2, rows.Single(r => r.Id == revolution).Depth);
        Assert.Equal(0, rows.Single(r => r.Id == history).ChildCount);
    }

    [Fact]
    public async Task MovingUnderItselfOrItsDescendant_IsRejected()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var parent = await CreateAsync(service, "والد");
        var child = await CreateAsync(service, "فرزند", parent);
        var grandChild = await CreateAsync(service, "نوه", child);

        var underSelf = await service.SaveAsync(new TopicSaveRequest(parent, parent, "والد", null, 0, true), Actor);
        var underChild = await service.SaveAsync(new TopicSaveRequest(parent, child, "والد", null, 0, true), Actor);
        var underGrandChild = await service.SaveAsync(new TopicSaveRequest(parent, grandChild, "والد", null, 0, true), Actor);

        Assert.Equal(TaxonomyError.ParentInvalid, underSelf.Error);
        Assert.Equal(TaxonomyError.ParentInvalid, underChild.Error);
        Assert.Equal(TaxonomyError.ParentInvalid, underGrandChild.Error);
        Assert.Null((await service.ListAsync()).Single(r => r.Id == parent).ParentId);
    }

    [Fact]
    public async Task ParentOptions_ExcludeTheTopicAndItsDescendants()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var parent = await CreateAsync(service, "والد");
        var child = await CreateAsync(service, "فرزند", parent);
        var other = await CreateAsync(service, "دیگری");

        var forParent = await service.ParentOptionsAsync(parent);
        var forNew = await service.ParentOptionsAsync(null);

        Assert.Equal(new[] { other }, forParent.Select(r => r.Id));
        Assert.Equal(3, forNew.Count);
        Assert.Contains(child, forNew.Select(r => r.Id));
    }

    [Fact]
    public async Task UnknownParent_IsRejected()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var result = await service.SaveAsync(new TopicSaveRequest(null, 999, "تاریخ", null, 0, true), Actor);

        Assert.Equal(TaxonomyError.ParentNotFound, result.Error);
    }

    [Fact]
    public async Task Slug_IsMadeFromName_AndDuplicatesGetANumber_AndRenameKeepsIt()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var first = await CreateAsync(service, "مسیر اقتصاد");
        var otherParent = await CreateAsync(service, "والد");
        var second = await CreateAsync(service, "مسیر اقتصاد", otherParent); // هم‌نام در والد دیگر مجاز است

        var rows = await service.ListAsync();
        Assert.Equal("مسیر-اقتصاد", rows.Single(r => r.Id == first).Slug);
        Assert.Equal("مسیر-اقتصاد-2", rows.Single(r => r.Id == second).Slug);

        await service.SaveAsync(new TopicSaveRequest(first, null, "نام کاملاً جدید", null, 0, true), Actor);

        Assert.Equal("مسیر-اقتصاد", (await service.GetAsync(first))!.Slug); // نشانی ثابت می‌ماند
    }

    [Fact]
    public async Task SiblingNames_MustBeUnique_EvenWithArabicLetters()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        await CreateAsync(service, "کتاب");

        var duplicate = await service.SaveAsync(new TopicSaveRequest(null, null, "كتاب", null, 0, true), Actor);

        Assert.Equal(TaxonomyError.NameDuplicate, duplicate.Error);
    }

    [Fact]
    public async Task Rename_ToItsOwnName_IsNotADuplicate()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var id = await CreateAsync(service, "تاریخ");

        var result = await service.SaveAsync(new TopicSaveRequest(id, null, "تاریخ", "📜", 5, true), Actor);

        Assert.True(result.Succeeded);
        var row = (await service.GetAsync(id))!;
        Assert.Equal("📜", row.Icon);
        Assert.Equal(5, row.SortOrder);
    }

    [Fact]
    public async Task InvalidInput_IsRejectedWithClearErrors()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var empty = await service.SaveAsync(new TopicSaveRequest(null, null, "   ", null, 0, true), Actor);
        var tooLong = await service.SaveAsync(new TopicSaveRequest(null, null, new string('ا', 101), null, 0, true), Actor);
        var longIcon = await service.SaveAsync(new TopicSaveRequest(null, null, "تاریخ", new string('x', 51), 0, true), Actor);
        var badOrder = await service.SaveAsync(new TopicSaveRequest(null, null, "تاریخ", null, -1, true), Actor);
        var missing = await service.SaveAsync(new TopicSaveRequest(404, null, "تاریخ", null, 0, true), Actor);

        Assert.Equal(TaxonomyError.NameRequired, empty.Error);
        Assert.Equal(TaxonomyError.NameTooLong, tooLong.Error);
        Assert.Equal(100, tooLong.Argument);
        Assert.Equal(TaxonomyError.IconTooLong, longIcon.Error);
        Assert.Equal(TaxonomyError.SortOrderInvalid, badOrder.Error);
        Assert.Equal(TaxonomyError.NotFound, missing.Error);
        Assert.Empty(await service.ListAsync());
    }

    [Fact]
    public async Task DeleteTopicWithContent_IsRejected_AndOnlyDeactivationIsPossible()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);

        var topicId = await CreateAsync(service, "تاریخ");
        var creator = await TaxonomyTestData.AddCreatorAsync(db);
        var content = await TaxonomyTestData.AddContentAsync(db, creator);
        db.ContentTopics.Add(new ContentTopic { ContentId = content.Id, TopicId = topicId });
        await db.SaveChangesAsync();

        var delete = await service.DeleteAsync(topicId, Actor);
        var deactivate = await service.SetActiveAsync(topicId, false, Actor);

        Assert.Equal(TaxonomyError.InUse, delete.Error);
        Assert.True(deactivate.Succeeded);
        var row = (await service.GetAsync(topicId))!;
        Assert.False(row.IsActive);
        Assert.Equal(1, row.ContentCount);
    }

    [Fact]
    public async Task DeleteTopicWithChildren_IsRejected()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var parent = await CreateAsync(service, "والد");
        await CreateAsync(service, "فرزند", parent);

        var result = await service.DeleteAsync(parent, Actor);

        Assert.Equal(TaxonomyError.HasChildren, result.Error);
        Assert.Equal(2, (await service.ListAsync()).Count);
    }

    [Fact]
    public async Task DeleteUnusedLeaf_Works_AndMissingTopicIsNotFound()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var id = await CreateAsync(service, "موقت");

        var deleted = await service.DeleteAsync(id, Actor);
        var again = await service.DeleteAsync(id, Actor);

        Assert.True(deleted.Succeeded);
        Assert.Equal(TaxonomyError.NotFound, again.Error);
        Assert.Empty(await service.ListAsync());
    }

    [Fact]
    public async Task SetActive_TogglesAndReportsMissing()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var service = CreateService(db);
        var id = await CreateAsync(service, "تاریخ");

        await service.SetActiveAsync(id, false, Actor);
        Assert.False((await service.GetAsync(id))!.IsActive);

        await service.SetActiveAsync(id, true, Actor);
        Assert.True((await service.GetAsync(id))!.IsActive);

        Assert.Equal(TaxonomyError.NotFound, (await service.SetActiveAsync(999, true, Actor)).Error);
    }
}
