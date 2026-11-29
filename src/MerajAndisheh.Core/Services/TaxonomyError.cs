namespace MerajAndisheh.Core.Services;

/// <summary>
/// دلیل رد شدن یک عملیات مدیریت طبقه‌بندی (مرحله‌ی ۸). فقط کد است؛ متن فارسی هر کد از فایل resx می‌آید
/// با کلید Panel.Taxonomy.Error.{نام کد}.
/// </summary>
public enum TaxonomyError
{
    NotFound = 1,
    NameRequired,
    NameTooLong,
    NameDuplicate,
    BioTooLong,
    IconTooLong,
    SortOrderInvalid,
    ParentNotFound,

    /// <summary>والد انتخابی خودِ موضوع یا یکی از زیرموضوع‌هایش است (حلقه می‌سازد).</summary>
    ParentInvalid,

    /// <summary>موضوع زیرموضوع دارد و حذف نمی‌شود.</summary>
    HasChildren,

    /// <summary>به محتوا وصل است و حذف نمی‌شود (قانون ۶.۷).</summary>
    InUse,

    AgeMinInvalid,
    AgeMaxInvalid,
    AgeOverlap,
    ThemeInvalid,
    LastActiveAgeGroup,

    /// <summary>عکس رد شد؛ دلیل دقیق در UploadError نتیجه است.</summary>
    PhotoInvalid
}
