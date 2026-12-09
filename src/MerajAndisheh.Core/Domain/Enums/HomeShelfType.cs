namespace MerajAndisheh.Core.Domain.Enums;

/// <summary>نوع قفسه‌ی صفحه‌ی اصلی (بخش ۶.۶).</summary>
public enum HomeShelfType : byte
{
    /// <summary>«پیشنهادهای شما» (شخصی‌سازی، مرحله‌ی ۲۰). تا آن مرحله همیشه خالی و پنهان است.</summary>
    Personalized = 1,

    /// <summary>«برترین‌های هفته»: بیشترین بازدید شمرده‌شده در ۷ روز اخیر (بخش ۳.۱۱).</summary>
    Trending = 2,

    /// <summary>تازه‌ترین‌ها.</summary>
    Latest = 3,

    /// <summary>محتوای یک موضوع (با زیرموضوع‌ها).</summary>
    ByTopic = 4,

    /// <summary>محتوایی که مدیر «ویژه» علامت زده است.</summary>
    Featured = 5
}
