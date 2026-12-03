namespace MerajAndisheh.Core.Services;

/// <summary>ورودی ثبت یک بازدید (مرحله‌ی ۱۳).</summary>
public sealed record ViewTrackRequest(
    int ContentId,
    Guid VisitorId,
    int? UserId,
    int? AgeGroupId,
    int? PrimaryTopicId,
    string? UserAgent);
