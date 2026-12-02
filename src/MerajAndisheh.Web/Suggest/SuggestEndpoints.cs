using MerajAndisheh.Core.Abstractions;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Web.AgeGate;

namespace MerajAndisheh.Web.Suggest;

/// <summary>
/// API سبک پیشنهاد زنده‌ی جستجو (بخش ۳.۷): GET /api/suggest?q=... ← حداکثر ۸ پیشنهاد (محتوا، موضوع، شخصیت)
/// با رعایت رده‌ی سنی کاربر. زیر ۲ نویسه فهرست خالی برمی‌گردد. پاسخ ذخیره‌ی کش نمی‌شود (به رده‌ی سنی وابسته است).
/// </summary>
public static class SuggestEndpoints
{
    public sealed record SuggestionDto(string Kind, string Title, string Url);

    public static IEndpointRouteBuilder MapSuggestEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/suggest", async (
            string? q,
            HttpContext http,
            IAgeContextAccessor ageContexts,
            ITopicCatalog topicCatalog,
            IContentSearchService search,
            CancellationToken cancellationToken) =>
        {
            http.Response.Headers.CacheControl = "no-store";

            if (!SuggestionRules.IsLongEnough(q))
                return Results.Json(Array.Empty<SuggestionDto>());

            var age = await ageContexts.GetAsync(http);
            var tree = await topicCatalog.GetTreeAsync(cancellationToken);
            var items = await search.SuggestAsync(q, age.Current ?? AgeGroupDefaults.Neutral, tree, cancellationToken);

            return Results.Json(items.Select(ToDto).ToList());
        });

        return app;
    }

    private static SuggestionDto ToDto(SearchSuggestion s) => s.Kind switch
    {
        SuggestionKind.Topic => new SuggestionDto("topic", s.Title, "/content?topic=" + s.Key),
        SuggestionKind.Person => new SuggestionDto("person", s.Title, "/content?person=" + s.Key),
        _ => new SuggestionDto("content", s.Title, "/content/" + Uri.EscapeDataString(s.Key))
    };
}
