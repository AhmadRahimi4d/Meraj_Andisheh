namespace MerajAndisheh.Core.Domain.Entities;

/// <summary>کلمه‌ی ممنوع (نرمال‌شده با SearchTextNormalizer). نظر حاوی آن، حتی از بزرگسال، وارد صف تأیید می‌شود.</summary>
public class BlockedWord
{
    public int Id { get; set; }

    public string Word { get; set; } = string.Empty;
}
