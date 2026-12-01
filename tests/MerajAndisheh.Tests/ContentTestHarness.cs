using System.Text;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MerajAndisheh.Tests;

/// <summary>
/// ابزار کمکی تست‌های مدیریت محتوا (مرحله‌ی ۹): سرویس کامل با دیسک موقت و ساعت دست‌ساز،
/// داده‌ی نمونه (موضوع، برچسب، شخصیت، اثرگذاری، رده‌ی سنی) و فایل‌های نمونه با امضای واقعی.
/// </summary>
public sealed class ContentTestHarness : IDisposable
{
    private const long Mb = 1024L * 1024L;

    public ContentTestHarness(AppDbContext db, int maxOtherMb = 100)
    {
        Root = Path.Combine(Path.GetTempPath(), "meraj-content-tests-" + Guid.NewGuid().ToString("N"));
        Clock = new FakeClock(new DateTime(2026, 11, 28, 10, 0, 0, DateTimeKind.Utc));
        Db = db;

        Storage = new LocalFileStorage(Options.Create(new FileStorageOptions { RootPath = Root }), Clock);
        Uploads = new FileUploadService(Storage, new FakeUploadLimitsProvider(new UploadLimits(500, maxOtherMb)));
        Service = new ContentAdminService(
            db, Uploads, Storage, new GanssContentHtmlSanitizer(), new ContentPublishValidator(), Clock,
            NullLogger<ContentAdminService>.Instance);
    }

    public string Root { get; }
    public FakeClock Clock { get; }
    public AppDbContext Db { get; }
    public LocalFileStorage Storage { get; }
    public FileUploadService Uploads { get; }
    public ContentAdminService Service { get; }

    public int CreatorId { get; private set; }
    public int TopicId { get; private set; }
    public int SecondTopicId { get; private set; }
    public int TagId { get; private set; }
    public int PersonId { get; private set; }
    public int ImpactLevelId { get; private set; }
    public int ChildAgeGroupId { get; private set; }
    public int AdultAgeGroupId { get; private set; }

    /// <summary>سازنده، دو موضوع، یک برچسب، یک شخصیت، یک سطح اثرگذاری و دو رده‌ی سنی.</summary>
    public async Task SeedAsync()
    {
        CreatorId = await TaxonomyTestData.AddCreatorAsync(Db);

        var topic = new Topic { Name = "تاریخ", Slug = "history" };
        var second = new Topic { Name = "رسانه", Slug = "media" };
        var tag = new Tag { Name = "کتاب", Slug = "book" };
        var person = new Person { Name = "استاد نمونه", Slug = "ostad" };
        var impact = new ImpactLevel { Name = "زیاد", SortOrder = 3 };
        var child = new AgeGroup { Key = "child", Name = "کودک", MinAge = 7, MaxAge = 11, ThemeKey = "playful", SortOrder = 1, IsActive = true };
        var adult = new AgeGroup { Key = "adult", Name = "بزرگسال", MinAge = 21, MaxAge = null, ThemeKey = "editorial", SortOrder = 4, IsActive = true };

        Db.Topics.Add(topic);
        Db.Topics.Add(second);
        Db.Tags.Add(tag);
        Db.People.Add(person);
        Db.ImpactLevels.Add(impact);
        Db.AgeGroups.Add(child);
        Db.AgeGroups.Add(adult);
        await Db.SaveChangesAsync();

        TopicId = topic.Id;
        SecondTopicId = second.Id;
        TagId = tag.Id;
        PersonId = person.Id;
        ImpactLevelId = impact.Id;
        ChildAgeGroupId = child.Id;
        AdultAgeGroupId = adult.Id;
    }

    /// <summary>درخواست ذخیره‌ی یک «مقاله‌ی کامل و قابل انتشار» (با تصویر شاخص)؛ تغییرها با with.</summary>
    public ContentSaveRequest CompleteArticle(int? id = null) => new(
        id,
        "مسیر اقتصاد",
        "خلاصه‌ی مقاله",
        MerajAndisheh.Core.Domain.Enums.ContentFormat.Article,
        "<p>متن مقاله</p>",
        null,
        12,
        false,
        Png("thumb.png"),
        [new ContentSourceInput("کتاب نمونه", "https://example.org/book", "فصل ۲")],
        [TopicId],
        [],
        [],
        [],
        [],
        [],
        null,
        MerajAndisheh.Core.Domain.Enums.FileKind.Main,
        null,
        MerajAndisheh.Core.Domain.Enums.FileKind.Main);

    /// <summary>درخواستِ فقط‌عنوان (برای پیش‌نویس ناقص).</summary>
    public static ContentSaveRequest TitleOnly(string title = "پیش‌نویس", MerajAndisheh.Core.Domain.Enums.ContentFormat format = MerajAndisheh.Core.Domain.Enums.ContentFormat.Article) => new(
        null, title, null, format, null, null, null, false, null,
        [], [], [], [], [], [], [], null,
        MerajAndisheh.Core.Domain.Enums.FileKind.Main, null, MerajAndisheh.Core.Domain.Enums.FileKind.Main);

    public static ContentUploadInput Png(string name = "a.png", int length = 32)
    {
        var bytes = new byte[length];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(bytes, 0);
        return new ContentUploadInput(new MemoryStream(bytes), name);
    }

    public static ContentUploadInput Mp4(string name = "clip.mp4")
    {
        var bytes = new byte[64];
        Encoding.ASCII.GetBytes("....ftypisom").CopyTo(bytes, 0);
        return new ContentUploadInput(new MemoryStream(bytes), name);
    }

    public static ContentUploadInput Pdf(string name = "doc.pdf")
    {
        var bytes = new byte[64];
        Encoding.ASCII.GetBytes("%PDF-1.7\n").CopyTo(bytes, 0);
        return new ContentUploadInput(new MemoryStream(bytes), name);
    }

    public static ContentUploadInput Exe(string name = "setup.png")
        => new(new MemoryStream([0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0, 4, 0, 0, 0, 0xFF, 0xFF, 0, 0, 0xB8]), name);

    public int FilesOnDisk()
        => Directory.Exists(Root) ? Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories).Count() : 0;

    public void Dispose()
    {
        if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true);
    }
}
