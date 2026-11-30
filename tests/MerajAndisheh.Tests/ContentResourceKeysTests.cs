using System.Xml.Linq;
using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>قاعده‌ی ثابت پروژه: همه‌ی متن‌های رابط از resx می‌آیند (مرحله‌ی ۹).</summary>
public class ContentResourceKeysTests
{
    private static HashSet<string> ResourceKeys()
    {
        var path = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web", "Resources", "SharedResource.resx");
        return XDocument.Load(path).Descendants("data")
            .Select(d => d.Attribute("name")!.Value)
            .ToHashSet(StringComparer.Ordinal);
    }

    [Fact]
    public void EveryContentSaveError_HasAPersianMessage()
    {
        var keys = ResourceKeys();

        foreach (var error in Enum.GetValues<ContentSaveError>())
        {
            Assert.Contains("Panel.Content.Error." + error, keys);
        }
    }

    [Fact]
    public void EveryPublishError_HasAPersianMessage()
    {
        var keys = ResourceKeys();

        foreach (var error in Enum.GetValues<PublishError>())
        {
            Assert.Contains("Panel.Content.Publish.Error." + error, keys);
        }
    }

    [Fact]
    public void EveryFormatStatusAndFileKind_HasAPersianName()
    {
        var keys = ResourceKeys();

        foreach (var format in Enum.GetValues<ContentFormat>()) Assert.Contains("Format." + format, keys);
        foreach (var status in Enum.GetValues<ContentStatus>()) Assert.Contains("Panel.Content.Status." + status, keys);
        foreach (var kind in Enum.GetValues<FileKind>()) Assert.Contains("Panel.Content.FileKind." + kind, keys);
    }

    [Fact]
    public void NoSourceMessage_SaysItCannotBePublished()
    {
        // متن دقیق بخش ۳.۳ و معیار مرحله‌ی ۹
        var path = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web", "Resources", "SharedResource.resx");
        var value = XDocument.Load(path).Descendants("data")
            .Single(d => d.Attribute("name")!.Value == "Panel.Content.Publish.Error.SourceRequired")
            .Element("value")!.Value;

        Assert.Equal("بدون منبع منتشر نمی‌شود.", value);
    }

    [Fact]
    public void ContentPages_UseNoHardcodedPersianText()
    {
        var folder = Path.Combine(SolutionPaths.Root(), "src", "MerajAndisheh.Web", "Areas", "Admin", "Pages", "Content");
        var files = Directory.GetFiles(folder, "*.cshtml", SearchOption.AllDirectories);

        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain(text, c => c is >= '\u0600' and <= '\u06FF');
        }
    }
}
