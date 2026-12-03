using MerajAndisheh.Core.Services;
using Xunit;

namespace MerajAndisheh.Tests;

public class FileSizeRulesTests
{
    [Fact]
    public void Bytes_AreShownAsIntegers()
    {
        var (number, unit) = FileSizeRules.Describe(512);
        Assert.Equal("۵۱۲", number);
        Assert.Equal(FileSizeUnit.Bytes, unit);
    }

    [Fact]
    public void Kilobytes_UseOneDecimalWithPersianSeparator()
    {
        var (number, unit) = FileSizeRules.Describe(1536);
        Assert.Equal("۱\u066B۵", number);
        Assert.Equal(FileSizeUnit.KiloBytes, unit);
    }

    [Fact]
    public void WholeMegabytes_HaveNoDecimal()
    {
        var (number, unit) = FileSizeRules.Describe(5L * 1024 * 1024);
        Assert.Equal("۵", number);
        Assert.Equal(FileSizeUnit.MegaBytes, unit);
    }

    [Fact]
    public void Gigabytes_AreTheLargestUnit()
    {
        var (_, unit) = FileSizeRules.Describe(5000L * 1024 * 1024 * 1024);
        Assert.Equal(FileSizeUnit.GigaBytes, unit);
    }
}
