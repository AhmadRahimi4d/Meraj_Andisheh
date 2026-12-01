using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>بخش‌های قالب ورود هوشمند (بخش ۷.۴ سند).</summary>
public enum SmartImportSection
{
    Title = 1,
    Summary,
    Format,
    Topics,
    Tags,
    People,
    AgeGroups,
    Impact,
    Minutes,
    Sources,
    Body
}

/// <summary>
/// نام بخش‌ها و نام‌های جایگزین آن‌ها، و نام قالب‌ها (با همه‌ی املاهای رایج). همه با «شکل استاندارد»
/// (TaxonomyNameRules.Canonical: «ي/ك» عربی، فاصله، نیم‌فاصله، ارقام و حروف بزرگ و کوچک) مقایسه می‌شوند.
/// </summary>
public static class SmartImportSections
{
    /// <summary>نام اصلی هر بخش، همان‌که در متن آماده (Prompt) می‌آید.</summary>
    public static IReadOnlyDictionary<SmartImportSection, string> PrimaryLabels { get; } = new Dictionary<SmartImportSection, string>
    {
        [SmartImportSection.Title] = "عنوان",
        [SmartImportSection.Summary] = "خلاصه",
        [SmartImportSection.Format] = "قالب",
        [SmartImportSection.Topics] = "موضوعات",
        [SmartImportSection.Tags] = "برچسب‌ها",
        [SmartImportSection.People] = "شخصیت‌ها",
        [SmartImportSection.AgeGroups] = "رده‌ی سنی",
        [SmartImportSection.Impact] = "اثرگذاری",
        [SmartImportSection.Minutes] = "مدت",
        [SmartImportSection.Sources] = "منابع",
        [SmartImportSection.Body] = "متن",
    };

    private static readonly Dictionary<string, SmartImportSection> LabelLookup = BuildLabelLookup();
    private static readonly Dictionary<string, ContentFormat> FormatLookup = BuildFormatLookup();

    /// <summary>بخشِ یک برچسب (مثلاً «رده سنی» یا «برچسب‌ها»)، یا false اگر ناشناخته باشد.</summary>
    public static bool TryGetSection(string label, out SmartImportSection section)
        => LabelLookup.TryGetValue(TaxonomyNameRules.Canonical(label), out section);

    /// <summary>قالبِ یک نام (مثلاً «ویدئو» یا «پی‌دی‌اف»)، یا false اگر ناشناخته باشد.</summary>
    public static bool TryGetFormat(string name, out ContentFormat format)
        => FormatLookup.TryGetValue(TaxonomyNameRules.Canonical(name), out format);

    private static Dictionary<string, SmartImportSection> BuildLabelLookup()
    {
        var map = new Dictionary<string, SmartImportSection>(StringComparer.Ordinal);

        void Add(SmartImportSection section, params string[] labels)
        {
            foreach (var label in labels) map[TaxonomyNameRules.Canonical(label)] = section;
        }

        Add(SmartImportSection.Title, "عنوان", "تیتر");
        Add(SmartImportSection.Summary, "خلاصه", "چکیده", "توضیح کوتاه");
        Add(SmartImportSection.Format, "قالب", "نوع", "نوع محتوا", "فرمت");
        Add(SmartImportSection.Topics, "موضوعات", "موضوع", "دسته‌بندی", "دسته بندی");
        Add(SmartImportSection.Tags, "برچسب‌ها", "برچسب", "برچسب ها", "تگ‌ها", "تگ", "کلیدواژه‌ها");
        Add(SmartImportSection.People, "شخصیت‌ها", "شخصیت", "شخصیت ها", "افراد");
        Add(SmartImportSection.AgeGroups, "رده‌ی سنی", "رده سنی", "رده‌های سنی", "رده های سنی", "رده", "مخاطب", "مخاطبان");
        Add(SmartImportSection.Impact, "اثرگذاری", "میزان اثرگذاری", "اثر گذاری", "تاثیرگذاری", "تأثیرگذاری");
        Add(SmartImportSection.Minutes, "مدت", "مدت زمان", "مدت مطالعه", "مدت تماشا", "دقیقه");
        Add(SmartImportSection.Sources, "منابع", "منبع", "مستندات", "ارجاعات");
        Add(SmartImportSection.Body, "متن", "متن مقاله", "بدنه", "محتوا");

        return map;
    }

    private static Dictionary<string, ContentFormat> BuildFormatLookup()
    {
        var map = new Dictionary<string, ContentFormat>(StringComparer.Ordinal);

        void Add(ContentFormat format, params string[] names)
        {
            foreach (var name in names) map[TaxonomyNameRules.Canonical(name)] = format;
        }

        Add(ContentFormat.Video, "ویدیو", "ویدئو", "video", "کلیپ");
        Add(ContentFormat.Audio, "صوت", "صوتی", "پادکست", "audio");
        Add(ContentFormat.Article, "مقاله", "article", "نوشته");
        Add(ContentFormat.Image, "اینفوگرافیک", "اینفوگراف", "تصویر", "image", "infographic");
        Add(ContentFormat.Pdf, "پی‌دی‌اف", "پی دی اف", "pdf");
        Add(ContentFormat.Presentation, "پاورپوینت", "پاوپوینت", "ارائه", "اسلاید", "presentation", "powerpoint");
        Add(ContentFormat.Book, "کتاب", "معرفی کتاب", "book");
        Add(ContentFormat.Film, "فیلم", "مستند", "پویانمایی", "انیمیشن", "فیلم و مستند", "film", "documentary");
        Add(ContentFormat.Document, "سند", "document", "ورد", "word");

        return map;
    }
}
