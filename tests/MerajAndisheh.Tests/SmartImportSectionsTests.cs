using System.Xml.Linq;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>
/// هماهنگی «متن آماده» (resx) با تجزیه‌گر: هر بخشی که متن آماده از هوش مصنوعی می‌خواهد باید توسط تجزیه‌گر شناخته شود،
/// و هر مشکل خروجی متن فارسی دارد (مرحله‌ی ۱۰).
/// </summary>
public class SmartImportSectionsTests
{
    private static Dictionary<string, string> Resources()
    {
        var path = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web", "Resources", "SharedResource.resx");
        return XDocument.Load(path).Descendants("data")
            .ToDictionary(d => d.Attribute("name")!.Value, d => d.Element("value")!.Value, StringComparer.Ordinal);
    }

    [Fact]
    public void EveryPrimaryLabel_IsRecognizedByTheParser()
    {
        foreach (var (section, label) in SmartImportSections.PrimaryLabels)
        {
            Assert.True(SmartImportSections.TryGetSection(label, out var found), label);
            Assert.Equal(section, found);
        }

        Assert.Equal(Enum.GetValues<SmartImportSection>().Length, SmartImportSections.PrimaryLabels.Count);
    }

    [Fact]
    public void PromptTemplate_AsksForEverySection_ByItsExactLabel()
    {
        var template = Resources()["Panel.SmartImport.PromptTemplate"];

        foreach (var label in SmartImportSections.PrimaryLabels.Values)
        {
            Assert.Contains("[" + label + "]", template);
        }
    }

    [Fact]
    public void PromptTemplate_HasTheFivePlaceholders_AndFormatsWithoutError()
    {
        var template = Resources()["Panel.SmartImport.PromptTemplate"];

        for (var i = 0; i < 5; i++) Assert.Contains("{" + i + "}", template);

        var text = string.Format(template, "- تاریخ", "- تگ", "- شخص", "کودک، جوان", "کم، زیاد");
        Assert.Contains("- تاریخ", text);
        Assert.Contains("کودک، جوان", text);
        Assert.DoesNotContain("{0}", text);
    }

    [Fact]
    public void FormatsListedInThePrompt_AreAllRecognized()
    {
        foreach (var name in new[] { "ویدیو", "صوت", "مقاله", "اینفوگرافیک", "پی‌دی‌اف", "پاورپوینت", "کتاب", "فیلم" })
        {
            Assert.True(SmartImportSections.TryGetFormat(name, out _), name);
        }
    }

    [Fact]
    public void EveryContentFormat_CanBeNamedInTheImport()
    {
        var reachable = new HashSet<ContentFormat>();
        foreach (var name in new[] { "ویدیو", "صوت", "مقاله", "اینفوگرافیک", "پی‌دی‌اف", "پاورپوینت", "کتاب", "فیلم", "سند" })
        {
            if (SmartImportSections.TryGetFormat(name, out var format)) reachable.Add(format);
        }

        foreach (var format in Enum.GetValues<ContentFormat>()) Assert.Contains(format, reachable);
    }

    [Fact]
    public void EveryIssueCode_HasAPersianMessage()
    {
        var resources = Resources();

        foreach (var code in Enum.GetValues<SmartImportIssueCode>())
        {
            Assert.True(resources.ContainsKey("Panel.SmartImport.Issue." + code), code.ToString());
        }
    }

    [Fact]
    public void SmartImportPages_UseNoHardcodedPersianText()
    {
        var page = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web", "Areas", "Admin", "Pages", "Content", "SmartImport", "Index.cshtml");
        var text = File.ReadAllText(page);

        Assert.DoesNotContain(text, c => c is >= '\u0600' and <= '\u06FF');
    }
}
