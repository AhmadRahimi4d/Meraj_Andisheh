using MerajAndisheh.Core.Services;

namespace MerajAndisheh.Core.Abstractions;

/// <summary>ثبت بازدید محتوا با قاعده‌ی ۳۰ دقیقه (بخش ۳.۹ و مرحله‌ی ۱۳).</summary>
public interface IViewTracker
{
    Task<ViewTrackOutcome> TrackAsync(ViewTrackRequest request, CancellationToken cancellationToken = default);
}
