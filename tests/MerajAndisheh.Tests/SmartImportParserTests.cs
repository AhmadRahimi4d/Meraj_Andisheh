using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>تجزیه‌گر قطعی ورود هوشمند (بخش ۷.۴ سند و معیارهای مرحله‌ی ۱۰).</summary>
public class SmartImportParserTests
{
    // نمونه‌ی کامل بخش ۷.۴ سند
    private const string FullSample = """
        [عنوان] مسیر اقتصاد مقاومتی
        [خلاصه] خلاصه‌ی کوتاه درباره‌ی اقتصاد مقاومتی.
        [قالب] مقاله
        [موضوعات] تاریخ > ایران معاصر ; رسانه
        [برچسب‌ها] تبلیغات, سواد رسانه‌ای
        [شخصیت‌ها] نام ۱ ; نام ۲
        [رده‌ی سنی] نوجوان, جوان
        [اثرگذاری] متوسط
        [مدت] 12
        [منابع]
        - عنوان منبع ۱ | https://example.org/a | توضیح کوتاه
        - عنوان منبع ۲ | | توضیح
        [متن]
        متن کامل مقاله.
        """;

    private static SmartImportData ParseOk(string input)
    {
        var result = SmartImportParser.Parse(input);
        Assert.True(result.Succeeded, string.Join(",", result.Errors.Select(e => e.Code)));
        return result.Data!;
    }

    // ------------------------------------------------------------ نمونه‌ی کامل

    [Fact]
    public void FullSample_FillsEveryField()
    {
        var data = ParseOk(FullSample);

        Assert.Equal("مسیر اقتصاد مقاومتی", data.Title);
        Assert.Equal("خلاصه‌ی کوتاه درباره‌ی اقتصاد مقاومتی.", data.Summary);
        Assert.Equal(ContentFormat.Article, data.Format);
        Assert.Equal(2, data.TopicPaths.Count);
        Assert.Equal(new[] { "تاریخ", "ایران معاصر" }, data.TopicPaths[0]);
        Assert.Equal(new[] { "رسانه" }, data.TopicPaths[1]);
        Assert.Equal(new[] { "تبلیغات", "سواد رسانه‌ای" }, data.Tags);
        Assert.Equal(new[] { "نام ۱", "نام ۲" }, data.People);
        Assert.Equal(new[] { "نوجوان", "جوان" }, data.AgeGroups);
        Assert.Equal("متوسط", data.Impact);
        Assert.Equal(12, data.Minutes);
        Assert.Equal(2, data.Sources.Count);
        Assert.Equal("عنوان منبع ۱", data.Sources[0].Title);
        Assert.Equal("https://example.org/a", data.Sources[0].Url);
        Assert.Equal("توضیح کوتاه", data.Sources[0].Note);
        Assert.Equal("عنوان منبع ۲", data.Sources[1].Title);
        Assert.Null(data.Sources[1].Url);
        Assert.Equal("توضیح", data.Sources[1].Note);
        Assert.Equal("<p>متن کامل مقاله.</p>", data.BodyHtml);
    }

    [Fact]
    public void FullSample_HasNoWarnings()
    {
        var result = SmartImportParser.Parse(FullSample);

        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void ArabicLettersAndPersianDigits_GiveTheSameResult()
    {
        var arabic = FullSample.Replace('ی', 'ي').Replace('ک', 'ك').Replace("12", "۱۲");

        var expected = ParseOk(FullSample);
        var actual = ParseOk(arabic);

        Assert.Equal(expected.Title, actual.Title);
        Assert.Equal(expected.Summary, actual.Summary);
        Assert.Equal(expected.Format, actual.Format);
        Assert.Equal(expected.TopicPaths.Select(p => string.Join(">", p)), actual.TopicPaths.Select(p => string.Join(">", p)));
        Assert.Equal(expected.Tags, actual.Tags);
        Assert.Equal(expected.People, actual.People);
        Assert.Equal(expected.AgeGroups, actual.AgeGroups);
        Assert.Equal(expected.Impact, actual.Impact);
        Assert.Equal(expected.Minutes, actual.Minutes);
        Assert.Equal(expected.Sources.Select(s => (s.Title, s.Url, s.Note)), actual.Sources.Select(s => (s.Title, s.Url, s.Note)));
        Assert.Equal(expected.BodyHtml, actual.BodyHtml);
    }

    // ------------------------------------------------------------ تحمل نسبت به نوشتار

    [Fact]
    public void CodeFence_AroundTheOutput_IsIgnored()
    {
        var data = ParseOk("```\n[عنوان] عنوان\n[خلاصه] خلاصه\n```");

        Assert.Equal("عنوان", data.Title);
        Assert.Equal("خلاصه", data.Summary);
    }

    [Fact]
    public void FenceWithLanguage_IsIgnoredToo()
    {
        var data = ParseOk("```text\n[عنوان] عنوان\n```");

        Assert.Equal("عنوان", data.Title);
    }

    [Theory]
    [InlineData("[رده‌ی سنی] نوجوان")]
    [InlineData("[رده ی سنی] نوجوان")]
    [InlineData("[رده سنی] نوجوان")]
    [InlineData("[ردهی‌سنی] نوجوان")]
    [InlineData("[رده‌های سنی]: نوجوان")]
    [InlineData("**[رده‌ی سنی]** نوجوان")]
    [InlineData("  [  رده‌ی سنی  ]   نوجوان")]
    public void LabelVariants_AreAllRecognized(string ageLine)
    {
        var data = ParseOk("[عنوان] ع\n" + ageLine);

        Assert.Equal(new[] { "نوجوان" }, data.AgeGroups);
    }

    [Fact]
    public void ValuesOnTheNextLine_AreAccepted()
    {
        var data = ParseOk("[عنوان]\nعنوان در خط بعد\n[خلاصه]\nخلاصه‌ی\nچندخطی");

        Assert.Equal("عنوان در خط بعد", data.Title);
        Assert.Equal("خلاصه‌ی چندخطی", data.Summary);
    }

    [Fact]
    public void ExtraWhitespaceAndMarkdownBold_AreRemovedFromValues()
    {
        var data = ParseOk("[عنوان]   **  عنوان    با   فاصله  **  \n[خلاصه] «خلاصه»");

        Assert.Equal("عنوان با فاصله", data.Title);
        Assert.Equal("خلاصه", data.Summary);
    }

    [Fact]
    public void WindowsLineEndings_Work()
    {
        var data = ParseOk("[عنوان] عنوان\r\n[خلاصه] خلاصه\r\n[متن]\r\nپاراگراف یک\r\n\r\nپاراگراف دو");

        Assert.Equal("<p>پاراگراف یک</p><p>پاراگراف دو</p>", data.BodyHtml);
    }

    [Fact]
    public void SectionOrder_DoesNotMatter_ExceptBodyMustBeLast()
    {
        var data = ParseOk("[خلاصه] خلاصه\n[مدت] 5\n[عنوان] عنوان");

        Assert.Equal("عنوان", data.Title);
        Assert.Equal("خلاصه", data.Summary);
        Assert.Equal(5, data.Minutes);
    }

    [Fact]
    public void BracketsInsideTheBody_AreNotTreatedAsSections()
    {
        var data = ParseOk("[عنوان] عنوان\n[متن]\nمتن با ارجاع [1] و [منبع] و [مدت]\n[برچسب‌ها] ظاهر بخش نیست");

        Assert.Empty(data.Tags);
        Assert.Contains("[1]", data.BodyHtml);
        Assert.Contains("[مدت]", data.BodyHtml);
        Assert.Contains("[برچسب‌ها] ظاهر بخش نیست", data.BodyHtml);
        Assert.Null(data.Minutes);
    }

    // ------------------------------------------------------------ خطاها (جلوی ساخت را می‌گیرد)

    [Fact]
    public void MissingTitle_IsAnError_AndNothingIsReturned()
    {
        var result = SmartImportParser.Parse("[خلاصه] فقط خلاصه\n[متن]\nمتن");

        Assert.False(result.Succeeded);
        Assert.Null(result.Data);
        Assert.Equal(SmartImportIssueCode.TitleMissing, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void EmptyTitle_IsAnError()
    {
        var result = SmartImportParser.Parse("[عنوان]   \n[خلاصه] x");

        Assert.Equal(SmartImportIssueCode.TitleMissing, Assert.Single(result.Errors).Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n \t ")]
    public void EmptyInput_IsAnError(string? input)
    {
        var result = SmartImportParser.Parse(input);

        Assert.Equal(SmartImportIssueCode.EmptyInput, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void TextWithoutAnySection_IsAnErrorAboutTheTitle()
    {
        var result = SmartImportParser.Parse("فقط یک متن معمولی بدون هیچ بخشی");

        Assert.Equal(SmartImportIssueCode.TitleMissing, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void TooLongInput_IsAnError()
    {
        var result = SmartImportParser.Parse("[عنوان] x\n[متن]\n" + new string('ا', SmartImportParser.MaxInputLength));

        Assert.Equal(SmartImportIssueCode.InputTooLong, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void UnknownFormat_IsAnError_WithTheValue()
    {
        var result = SmartImportParser.Parse("[عنوان] ع\n[قالب] رمان");

        var error = Assert.Single(result.Errors);
        Assert.Equal(SmartImportIssueCode.FormatUnknown, error.Code);
        Assert.Equal("رمان", error.Argument);
    }

    [Fact]
    public void CopiedFormatOptionsList_IsAnError()
    {
        var result = SmartImportParser.Parse("[عنوان] ع\n[قالب] ویدیو | صوت | مقاله | اینفوگرافیک");

        Assert.Equal(SmartImportIssueCode.FormatUnknown, Assert.Single(result.Errors).Code);
    }

    // ------------------------------------------------------------ قالب

    [Theory]
    [InlineData("ویدیو", ContentFormat.Video)]
    [InlineData("ويديو", ContentFormat.Video)]
    [InlineData("ویدئو", ContentFormat.Video)]
    [InlineData("صوت", ContentFormat.Audio)]
    [InlineData("پادکست", ContentFormat.Audio)]
    [InlineData("مقاله", ContentFormat.Article)]
    [InlineData("اینفوگرافیک", ContentFormat.Image)]
    [InlineData("پی‌دی‌اف", ContentFormat.Pdf)]
    [InlineData("پی دی اف", ContentFormat.Pdf)]
    [InlineData("PDF", ContentFormat.Pdf)]
    [InlineData("پاورپوینت", ContentFormat.Presentation)]
    [InlineData("کتاب", ContentFormat.Book)]
    [InlineData("فیلم", ContentFormat.Film)]
    [InlineData("مستند", ContentFormat.Film)]
    [InlineData("سند", ContentFormat.Document)]
    [InlineData("مقاله (متنی)", ContentFormat.Article)]
    [InlineData("**ویدیو**", ContentFormat.Video)]
    public void FormatNames_AreRecognized(string name, ContentFormat expected)
    {
        Assert.Equal(expected, ParseOk("[عنوان] ع\n[قالب] " + name).Format);
    }

    [Fact]
    public void MissingFormat_DefaultsToArticle_WithAWarning()
    {
        var result = SmartImportParser.Parse("[عنوان] ع");

        Assert.True(result.Succeeded);
        Assert.Equal(ContentFormat.Article, result.Data!.Format);
        Assert.Contains(result.Warnings, w => w.Code == SmartImportIssueCode.FormatMissing);
    }

    // ------------------------------------------------------------ فهرست‌ها

    [Fact]
    public void Topics_AreSplitIntoPaths_WithDifferentSeparators()
    {
        var data = ParseOk("[عنوان] ع\n[موضوعات] تاریخ > ایران معاصر ؛ رسانه › تبلیغات ; اقتصاد");

        Assert.Equal(3, data.TopicPaths.Count);
        Assert.Equal(new[] { "تاریخ", "ایران معاصر" }, data.TopicPaths[0]);
        Assert.Equal(new[] { "رسانه", "تبلیغات" }, data.TopicPaths[1]);
        Assert.Equal(new[] { "اقتصاد" }, data.TopicPaths[2]);
    }

    [Fact]
    public void DuplicateTopicPaths_AreRemoved_EvenWithDifferentWriting()
    {
        var data = ParseOk("[عنوان] ع\n[موضوعات] کتاب ; كتاب ;  کتاب ");

        Assert.Single(data.TopicPaths);
    }

    [Fact]
    public void Tags_AcceptPersianCommas_Hashes_AndRemoveDuplicates()
    {
        var data = ParseOk("[عنوان] ع\n[برچسب‌ها] #تبلیغات، سواد رسانه‌ای, تبلیغات ; - جنگ نرم");

        Assert.Equal(new[] { "تبلیغات", "سواد رسانه‌ای", "جنگ نرم" }, data.Tags);
    }

    [Fact]
    public void People_AcceptSemicolonsAndNewlines()
    {
        var data = ParseOk("[عنوان] ع\n[شخصیت‌ها]\n- علی احمدی ؛ حسن رضایی\n- مریم کریمی");

        Assert.Equal(new[] { "علی احمدی", "حسن رضایی", "مریم کریمی" }, data.People);
    }

    [Fact]
    public void AgeGroups_AcceptSeveralSeparators()
    {
        var data = ParseOk("[عنوان] ع\n[رده‌ی سنی] کودک، نوجوان | جوان / بزرگسال");

        Assert.Equal(new[] { "کودک", "نوجوان", "جوان", "بزرگسال" }, data.AgeGroups);
    }

    // ------------------------------------------------------------ مدت

    [Theory]
    [InlineData("12", 12)]
    [InlineData("۱۲", 12)]
    [InlineData("١٢", 12)]
    [InlineData("12 دقیقه", 12)]
    [InlineData("حدود ۴۵ دقیقه", 45)]
    [InlineData("0", 0)]
    public void Minutes_AreReadFromAnyDigits(string text, int expected)
    {
        Assert.Equal(expected, ParseOk("[عنوان] ع\n[مدت] " + text).Minutes);
    }

    [Theory]
    [InlineData("زیاد")]
    [InlineData("10001")]
    [InlineData("99999999999")]
    public void InvalidMinutes_AreIgnored_WithAWarning(string text)
    {
        var result = SmartImportParser.Parse("[عنوان] ع\n[مدت] " + text);

        Assert.True(result.Succeeded);
        Assert.Null(result.Data!.Minutes);
        Assert.Contains(result.Warnings, w => w.Code == SmartImportIssueCode.MinutesInvalid);
    }

    // ------------------------------------------------------------ منابع

    [Fact]
    public void Sources_AcceptDifferentBullets_AndKeepNotesWithPipes()
    {
        var data = ParseOk("[عنوان] ع\n[منابع]\n- منبع الف | https://example.org/a | توضیح\n• منبع ب\n* منبع ج | | یک | دو\n1. منبع د | https://example.org/d\n2) منبع هـ");

        Assert.Equal(new[] { "منبع الف", "منبع ب", "منبع ج", "منبع د", "منبع هـ" }, data.Sources.Select(s => s.Title));
        Assert.Equal("https://example.org/a", data.Sources[0].Url);
        Assert.Null(data.Sources[1].Url);
        Assert.Equal("یک | دو", data.Sources[2].Note);
        Assert.Equal("https://example.org/d", data.Sources[3].Url);
    }

    [Fact]
    public void MarkdownLinkInSource_BecomesTitleAndUrl()
    {
        var data = ParseOk("[عنوان] ع\n[منابع]\n- [کتاب نمونه](https://example.org/book) | | فصل ۲");

        var source = Assert.Single(data.Sources);
        Assert.Equal("کتاب نمونه", source.Title);
        Assert.Equal("https://example.org/book", source.Url);
        Assert.Equal("فصل ۲", source.Note);
    }

    [Fact]
    public void InvalidSourceUrl_IsDropped_ButTheSourceIsKept_WithAWarning()
    {
        var result = SmartImportParser.Parse("[عنوان] ع\n[قالب] مقاله\n[منابع]\n- منبع | javascript:alert(1) | توضیح");

        var source = Assert.Single(result.Data!.Sources);
        Assert.Equal("منبع", source.Title);
        Assert.Null(source.Url);
        Assert.Equal("توضیح", source.Note);
        var warning = Assert.Single(result.Warnings);
        Assert.Equal(SmartImportIssueCode.SourceUrlInvalid, warning.Code);
        Assert.Equal("منبع", warning.Argument);
    }

    [Fact]
    public void SourceWithoutTitle_IsSkipped_WithAWarning()
    {
        var result = SmartImportParser.Parse("[عنوان] ع\n[منابع]\n- | https://example.org | بدون عنوان\n- منبع درست");

        Assert.Equal(new[] { "منبع درست" }, result.Data!.Sources.Select(s => s.Title));
        Assert.Contains(result.Warnings, w => w.Code == SmartImportIssueCode.SourceTitleMissing);
    }

    [Fact]
    public void EmptySourcesSection_GivesNoSources()
    {
        var data = ParseOk("[عنوان] ع\n[منابع]\n[متن]\nمتن");

        Assert.Empty(data.Sources);
    }

    // ------------------------------------------------------------ بخش‌های ناشناخته و تکراری

    [Fact]
    public void UnknownSection_IsIgnored_WithAWarning_AndItsLinesAreDropped()
    {
        var result = SmartImportParser.Parse("[عنوان] ع\n[قالب] مقاله\n[یادداشت مترجم] این بخش ناشناخته است\nخط ادامه‌ی ناشناخته\n[خلاصه] خلاصه");

        Assert.True(result.Succeeded);
        Assert.Equal("خلاصه", result.Data!.Summary);
        Assert.Equal("ع", result.Data.Title);
        var warning = Assert.Single(result.Warnings);
        Assert.Equal(SmartImportIssueCode.UnknownSection, warning.Code);
        Assert.Equal("یادداشت مترجم", warning.Argument);
    }

    [Fact]
    public void DuplicateSection_KeepsTheFirst_WithAWarning()
    {
        var result = SmartImportParser.Parse("[عنوان] اولی\n[عنوان] دومی\nخط ادامه");

        Assert.Equal("اولی", result.Data!.Title);
        Assert.Contains(result.Warnings, w => w.Code == SmartImportIssueCode.DuplicateSection);
    }

    // ------------------------------------------------------------ متن

    [Fact]
    public void Body_PlainText_IsConvertedToHtml()
    {
        var data = ParseOk("[عنوان] ع\n[متن]\n# سرتیتر\n\nیک پاراگراف **مهم**.\n\n- یک\n- دو");

        Assert.Equal("<h2>سرتیتر</h2><p>یک پاراگراف <strong>مهم</strong>.</p><ul><li>یک</li><li>دو</li></ul>", data.BodyHtml);
    }

    [Fact]
    public void Body_Html_IsKeptAsIs()
    {
        var data = ParseOk("[عنوان] ع\n[متن]\n<p>سلام</p><h2>تیتر</h2>");

        Assert.Equal("<p>سلام</p><h2>تیتر</h2>", data.BodyHtml);
    }

    [Fact]
    public void Body_ScriptInPlainText_IsEncoded()
    {
        var data = ParseOk("[عنوان] ع\n[متن]\nمتن <script>alert(1)</script>");

        Assert.DoesNotContain("<script", data.BodyHtml);
    }

    [Fact]
    public void NoBodySection_GivesNullBody()
    {
        Assert.Null(ParseOk("[عنوان] ع").BodyHtml);
    }
}
