using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

public enum CommentPostStatus
{
    /// <summary>نظر ثبت شد (وضعیت در Result.CommentStatus).</summary>
    Created = 0,
    ContentNotFound = 1,
    UserNotFound = 2,
    Empty = 3,
    TooLong = 4,
    HasLink = 5,

    /// <summary>سقف ۵ نظر در ساعت.</summary>
    RateLimited = 6
}

public sealed record CommentPostResult(CommentPostStatus Status, CommentStatus? CommentStatus = null);
