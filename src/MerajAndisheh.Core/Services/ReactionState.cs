namespace MerajAndisheh.Core.Services;

/// <summary>وضعیت لایک و علاقه‌مندی یک محتوا برای یک بازدیدکننده + شمارنده‌ی لایک (برای ورودنکرده هر دو false است).</summary>
public sealed record ReactionState(bool Liked, bool Bookmarked, int LikeCount);

/// <summary>نتیجه‌ی تغییر لایک: وضعیت تازه و شمارنده‌ی درست‌شده.</summary>
public sealed record LikeToggleResult(bool IsOn, int LikeCount);
