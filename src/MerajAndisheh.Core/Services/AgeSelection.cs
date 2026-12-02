namespace MerajAndisheh.Core.Services;

/// <summary>
/// نتیجه‌ی تعیین رده‌ی سنی یک بازدیدکننده. HasChosen=false یعنی هنوز انتخاب نکرده (دروازه‌ی سن باید نمایش داده شود)
/// و Group رده‌ی پیش‌فرض (بزرگسال) است.
/// </summary>
public sealed record AgeSelection(AgeGroupOption? Group, bool HasChosen);
