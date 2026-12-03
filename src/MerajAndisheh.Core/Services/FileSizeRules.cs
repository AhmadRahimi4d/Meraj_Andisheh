using System.Globalization;

namespace MerajAndisheh.Core.Services;

public enum FileSizeUnit
{
    Bytes = 0,
    KiloBytes = 1,
    MegaBytes = 2,
    GigaBytes = 3
}

/// <summary>حجم فایل برای نمایش (کارت اطلاعات فایل): عدد با رقم فارسی و یک رقم اعشار (جداکننده‌ی «٫») + واحد.</summary>
public static class FileSizeRules
{
    public static (string Number, FileSizeUnit Unit) Describe(long bytes)
    {
        if (bytes < 0) bytes = 0;

        double value = bytes;
        var unit = FileSizeUnit.Bytes;

        while (value >= 1024 && unit < FileSizeUnit.GigaBytes)
        {
            value /= 1024;
            unit++;
        }

        var text = unit == FileSizeUnit.Bytes
            ? ((long)value).ToString(CultureInfo.InvariantCulture)
            : Math.Round(value, 1, MidpointRounding.AwayFromZero).ToString("0.#", CultureInfo.InvariantCulture);

        return (PersianDate.ToPersianDigits(text.Replace('.', '\u066B')), unit);
    }
}
