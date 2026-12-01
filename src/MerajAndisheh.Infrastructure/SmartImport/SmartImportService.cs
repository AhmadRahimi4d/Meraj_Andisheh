using MerajAndisheh.Core.Domain.Enums;
using MerajAndisheh.Core.Services;
using MerajAndisheh.Infrastructure.Content;
using MerajAndisheh.Infrastructure.Data;
using MerajAndisheh.Infrastructure.Taxonomy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MerajAndisheh.Infrastructure.SmartImport;

/// <summary>
/// ورود هوشمند (content.manage؛ مرحله‌ی ۱۰): داده‌ی «متن آماده» (نام‌های فعلی سایت)، تطبیق خروجی هوش مصنوعی با سایت، و ساخت
/// پیش‌نویس. نتیجه همیشه «پیش‌نویس» است (انتشار با مدیر). موضوع، برچسب و شخصیت ناموجود خودکار ساخته نمی‌شود؛ فقط اگر مدیر در
/// پیش‌نمایش تیک زده باشد و دسترسی طبقه‌بندی داشته باشد (canCreateTaxonomy). اول پیش‌نویس با موردهای موجود ذخیره می‌شود و فقط اگر
/// موفق بود موردهای تازه ساخته و وصل می‌شود؛ پس ورودی خراب هیچ موضوع یا برچسب بی‌صاحبی نمی‌سازد.
/// </summary>
public sealed class SmartImportService(
    AppDbContext db,
    ContentAdminService content,
    TopicAdminService topics,
    TagAdminService tags,
    PersonAdminService people,
    ILogger<SmartImportService> logger)
{
    private const int MaxPromptItems = 300;

    private static readonly Dictionary<string, string[]> AgeGroupAliases = new(StringComparer.Ordinal)
    {
        ["child"] = ["کودک", "کودکان", "بچه", "بچه‌ها"],
        ["teen"] = ["نوجوان", "نوجوانان"],
        ["youth"] = ["جوان", "جوانان"],
        ["adult"] = ["بزرگسال", "بزرگسالان", "والدین", "مربی", "مربیان"],
    };

    // ------------------------------------------------------------------ متن آماده

    /// <summary>نام‌های فعلی سایت برای متن آماده (هر فهرست حداکثر ۳۰۰ مورد).</summary>
    public async Task<SmartImportPromptData> GetPromptDataAsync(CancellationToken cancellationToken = default)
    {
        var topicRows = await db.Topics
            .AsNoTracking()
            .Where(t => t.IsActive)
            .Select(t => new { t.Id, t.ParentId, t.Name, t.SortOrder })
            .ToListAsync(cancellationToken);

        var byId = topicRows.ToDictionary(t => t.Id);
        var paths = TopicTreeRules
            .Flatten(topicRows.Select(t => new TopicNode(t.Id, t.ParentId, t.Name, t.SortOrder)))
            .Select(entry => PathOf(entry.Node.Id, byId.ToDictionary(p => p.Key, p => (p.Value.ParentId, p.Value.Name))))
            .Take(MaxPromptItems)
            .ToList();

        var tagNames = await db.Tags.AsNoTracking().OrderBy(t => t.Name).Select(t => t.Name).Take(MaxPromptItems).ToListAsync(cancellationToken);
        var peopleNames = await db.People.AsNoTracking().OrderBy(p => p.Name).Select(p => p.Name).Take(MaxPromptItems).ToListAsync(cancellationToken);
        var ageGroupNames = await db.AgeGroups.AsNoTracking().Where(a => a.IsActive).OrderBy(a => a.SortOrder).ThenBy(a => a.Id).Select(a => a.Name).ToListAsync(cancellationToken);
        var impactNames = await db.ImpactLevels.AsNoTracking().OrderBy(i => i.SortOrder).ThenBy(i => i.Id).Select(i => i.Name).ToListAsync(cancellationToken);

        return new SmartImportPromptData(paths, tagNames, peopleNames, ageGroupNames, impactNames);
    }

    private static string PathOf(int id, Dictionary<int, (int? ParentId, string Name)> byId)
    {
        var names = new List<string>();
        int? current = id;
        var guard = 0;

        while (current is not null && byId.TryGetValue(current.Value, out var node) && guard++ < 50)
        {
            names.Insert(0, node.Name);
            current = node.ParentId;
        }

        return string.Join(" > ", names);
    }

    // ------------------------------------------------------------------ تطبیق با سایت

    public async Task<SmartImportPreview> AnalyzeAsync(SmartImportData data, CancellationToken cancellationToken = default)
    {
        var warnings = new List<SmartImportIssue>();

        var index = await LoadTopicIndexAsync(cancellationToken);
        var topicMatches = data.TopicPaths.Select((path, i) => MatchTopic(index, i, path)).ToList();

        var existingTags = await db.Tags.AsNoTracking().Select(t => new { t.Id, t.Name }).ToListAsync(cancellationToken);
        var tagByName = FirstByCanonical(existingTags.Select(t => (t.Name, t.Id)));
        var tagMatches = data.Tags.Select((name, i) => new SmartImportNameMatch(i, name, tagByName.TryGetValue(TaxonomyNameRules.Canonical(name), out var id) ? id : null)).ToList();

        var existingPeople = await db.People.AsNoTracking().Select(p => new { p.Id, p.Name }).ToListAsync(cancellationToken);
        var personByName = FirstByCanonical(existingPeople.Select(p => (p.Name, p.Id)));
        var personMatches = data.People.Select((name, i) => new SmartImportNameMatch(i, name, personByName.TryGetValue(TaxonomyNameRules.Canonical(name), out var id) ? id : null)).ToList();

        var ageGroupRows = await db.AgeGroups.AsNoTracking().Select(a => new { a.Id, a.Key, a.Name }).ToListAsync(cancellationToken);
        var ageGroupIds = new List<int>();
        foreach (var name in data.AgeGroups)
        {
            var id = MatchAgeGroup(name, ageGroupRows.Select(a => (a.Id, a.Key, a.Name)).ToList());
            if (id is null) warnings.Add(new SmartImportIssue(SmartImportIssueCode.AgeGroupUnknown, name));
            else if (!ageGroupIds.Contains(id.Value)) ageGroupIds.Add(id.Value);
        }

        int? impactId = null;
        if (data.Impact is not null)
        {
            var levels = await db.ImpactLevels.AsNoTracking().Select(i => new { i.Id, i.Name }).ToListAsync(cancellationToken);
            var byName = FirstByCanonical(levels.Select(l => (l.Name, l.Id)));
            if (byName.TryGetValue(TaxonomyNameRules.Canonical(data.Impact), out var found)) impactId = found;
            else warnings.Add(new SmartImportIssue(SmartImportIssueCode.ImpactUnknown, data.Impact));
        }

        return new SmartImportPreview(data, topicMatches, tagMatches, personMatches, ageGroupIds, impactId, warnings);
    }

    // ------------------------------------------------------------------ ساخت پیش‌نویس

    public async Task<SmartImportResult> CreateDraftAsync(
        SmartImportData data,
        SmartImportChoices choices,
        bool canCreateTaxonomy,
        int actingUserId,
        CancellationToken cancellationToken = default)
    {
        var preview = await AnalyzeAsync(data, cancellationToken);
        var warnings = new List<SmartImportIssue>(preview.Warnings);

        var topicIds = preview.Topics.Where(t => t.Exists).Select(t => t.TopicId!.Value).ToList();
        var tagIds = preview.Tags.Where(t => t.Exists).Select(t => t.Id!.Value).ToList();
        var personIds = preview.People.Where(p => p.Exists).Select(p => p.Id!.Value).ToList();

        // ۱) پیش‌نویس با موردهای موجود؛ اگر ناموفق بود هیچ‌چیز تازه‌ای ساخته نمی‌شود
        var saved = await content.SaveAsync(BuildRequest(null, preview, topicIds, tagIds, personIds), actingUserId, cancellationToken);
        if (!saved.Succeeded) return new SmartImportResult(saved, 0, 0, 0, warnings);

        // ۲) ساختن و وصل‌کردن موردهای انتخاب‌شده (فقط با دسترسی طبقه‌بندی)
        var createdTopics = 0;
        var createdTags = 0;
        var createdPeople = 0;

        var wantsCreate = choices.Any && preview.HasCreateSuggestions;
        if (wantsCreate && !canCreateTaxonomy)
        {
            foreach (var t in preview.Topics.Where(t => !t.Exists && choices.CreateTopicIndexes.Contains(t.Index)))
                warnings.Add(new SmartImportIssue(SmartImportIssueCode.CreateNotAllowed, string.Join(" > ", t.Path)));
            foreach (var t in preview.Tags.Where(t => !t.Exists && choices.CreateTagIndexes.Contains(t.Index)))
                warnings.Add(new SmartImportIssue(SmartImportIssueCode.CreateNotAllowed, t.Name));
            foreach (var p in preview.People.Where(p => !p.Exists && choices.CreatePersonIndexes.Contains(p.Index)))
                warnings.Add(new SmartImportIssue(SmartImportIssueCode.CreateNotAllowed, p.Name));
        }
        else if (wantsCreate)
        {
            var index = await LoadTopicIndexAsync(cancellationToken);

            foreach (var match in preview.Topics.Where(t => !t.Exists && choices.CreateTopicIndexes.Contains(t.Index)))
            {
                var created = await CreateTopicChainAsync(index, match.Path, actingUserId, cancellationToken);
                if (created.TopicId is null)
                {
                    warnings.Add(new SmartImportIssue(SmartImportIssueCode.CreateFailed, string.Join(" > ", match.Path)));
                    continue;
                }

                createdTopics += created.CreatedCount;
                if (!topicIds.Contains(created.TopicId.Value)) topicIds.Add(created.TopicId.Value);
            }

            foreach (var match in preview.Tags.Where(t => !t.Exists && choices.CreateTagIndexes.Contains(t.Index)))
            {
                var result = await tags.SaveAsync(new TagSaveRequest(null, match.Name), actingUserId, cancellationToken);
                if (!result.Succeeded) { warnings.Add(new SmartImportIssue(SmartImportIssueCode.CreateFailed, match.Name)); continue; }

                createdTags++;
                tagIds.Add(result.Id!.Value);
            }

            foreach (var match in preview.People.Where(p => !p.Exists && choices.CreatePersonIndexes.Contains(p.Index)))
            {
                var result = await people.SaveAsync(new PersonSaveRequest(null, match.Name, null, null, null, false), actingUserId, cancellationToken);
                if (!result.Succeeded) { warnings.Add(new SmartImportIssue(SmartImportIssueCode.CreateFailed, match.Name)); continue; }

                createdPeople++;
                personIds.Add(result.Id!.Value);
            }

            if (createdTopics + createdTags + createdPeople > 0)
            {
                var resaved = await content.SaveAsync(BuildRequest(saved.Id, preview, topicIds, tagIds, personIds), actingUserId, cancellationToken);
                if (!resaved.Succeeded)
                {
                    // پیش‌نویس هست ولی موردهای تازه وصل نشد؛ مدیر در فرم محتوا خودش وصل می‌کند
                    logger.LogWarning("Smart import draft {ContentId} kept without the newly created items: {Error}", saved.Id, resaved.Error);
                    warnings.Add(new SmartImportIssue(SmartImportIssueCode.CreateFailed, data.Title));
                }
            }
        }

        logger.LogInformation(
            "Smart import created draft {ContentId} by user {ActorId} (topics {Topics}, tags {Tags}, people {People} created)",
            saved.Id, actingUserId, createdTopics, createdTags, createdPeople);

        return new SmartImportResult(saved, createdTopics, createdTags, createdPeople, warnings);
    }

    private static ContentSaveRequest BuildRequest(
        int? id, SmartImportPreview preview, IReadOnlyList<int> topicIds, IReadOnlyList<int> tagIds, IReadOnlyList<int> personIds)
    {
        var data = preview.Data;

        return new ContentSaveRequest(
            id,
            data.Title,
            data.Summary,
            data.Format,
            data.BodyHtml,
            preview.ImpactLevelId,
            data.Minutes,
            false,
            null,
            data.Sources.Select(s => new ContentSourceInput(s.Title, s.Url, s.Note)).ToList(),
            topicIds,
            tagIds,
            personIds,
            preview.AgeGroupIds,
            [],
            [],
            null,
            FileKind.Main,
            null,
            FileKind.Main);
    }

    // ------------------------------------------------------------------ موضوعات

    /// <summary>درخت موضوعات برای تطبیق نام‌ها: فرزندانِ هر والد (کلید ۰ = ریشه) به‌همراه نام استاندارد.</summary>
    private sealed class TopicIndex
    {
        public Dictionary<int, Dictionary<string, int>> Children { get; } = new();
        public Dictionary<string, List<int>> ByName { get; } = new(StringComparer.Ordinal);

        public void Add(int id, int? parentId, string name)
        {
            var canonical = TaxonomyNameRules.Canonical(name);
            var parentKey = parentId ?? 0;

            if (!Children.TryGetValue(parentKey, out var siblings)) Children[parentKey] = siblings = new Dictionary<string, int>(StringComparer.Ordinal);
            siblings.TryAdd(canonical, id);

            if (!ByName.TryGetValue(canonical, out var ids)) ByName[canonical] = ids = [];
            ids.Add(id);
        }
    }

    private async Task<TopicIndex> LoadTopicIndexAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Topics.AsNoTracking().Select(t => new { t.Id, t.ParentId, t.Name }).OrderBy(t => t.Id).ToListAsync(cancellationToken);

        var index = new TopicIndex();
        foreach (var row in rows) index.Add(row.Id, row.ParentId, row.Name);
        return index;
    }

    private static SmartImportTopicMatch MatchTopic(TopicIndex index, int position, IReadOnlyList<string> path)
    {
        int parent = 0;
        int? parentId = null;

        for (var i = 0; i < path.Count; i++)
        {
            var canonical = TaxonomyNameRules.Canonical(path[i]);

            if (index.Children.TryGetValue(parent, out var siblings) && siblings.TryGetValue(canonical, out var found))
            {
                parent = found;
                parentId = found;
                continue;
            }

            // هوش مصنوعی گاهی فقط نام برگ را می‌نویسد: اگر در کل درخت دقیقاً یک موضوع با این نام هست، همان
            if (path.Count == 1 && index.ByName.TryGetValue(canonical, out var ids) && ids.Count == 1)
                return new SmartImportTopicMatch(position, path, ids[0], null, []);

            return new SmartImportTopicMatch(position, path, null, parentId, path.Skip(i).ToList());
        }

        return new SmartImportTopicMatch(position, path, parentId, null, []);
    }

    /// <summary>بخش‌های ناموجودِ مسیر را به ترتیب می‌سازد (بخش‌های ساخته‌شده در همین ورودی دوباره ساخته نمی‌شود).</summary>
    private async Task<(int? TopicId, int CreatedCount)> CreateTopicChainAsync(
        TopicIndex index, IReadOnlyList<string> path, int actingUserId, CancellationToken cancellationToken)
    {
        var match = MatchTopic(index, 0, path);
        if (match.Exists) return (match.TopicId, 0);

        var parentId = match.ExistingParentId;
        var created = 0;

        foreach (var name in match.MissingSegments)
        {
            var result = await topics.SaveAsync(new TopicSaveRequest(null, parentId, name, null, 0, true), actingUserId, cancellationToken);
            if (!result.Succeeded) return (null, created);

            index.Add(result.Id!.Value, parentId, name);
            parentId = result.Id.Value;
            created++;
        }

        return (parentId, created);
    }

    // ------------------------------------------------------------------ نام‌ها

    private static Dictionary<string, int> FirstByCanonical(IEnumerable<(string Name, int Id)> items)
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (name, id) in items.OrderBy(i => i.Id)) map.TryAdd(TaxonomyNameRules.Canonical(name), id);
        return map;
    }

    /// <summary>رده‌ی سنی با نام، کلید (child…) یا نام‌های رایج؛ در نهایت اگر نامِ رده با این عبارت شروع شود.</summary>
    private static int? MatchAgeGroup(string value, IReadOnlyList<(int Id, string Key, string Name)> groups)
    {
        var canonical = TaxonomyNameRules.Canonical(value);
        if (canonical.Length == 0) return null;

        foreach (var group in groups)
        {
            if (canonical == TaxonomyNameRules.Canonical(group.Name) || canonical == TaxonomyNameRules.Canonical(group.Key)) return group.Id;
        }

        foreach (var (key, aliases) in AgeGroupAliases)
        {
            if (!aliases.Any(a => TaxonomyNameRules.Canonical(a) == canonical)) continue;

            var group = groups.FirstOrDefault(g => g.Key == key);
            if (group.Id != 0) return group.Id;
        }

        if (canonical.Length >= 3)
        {
            foreach (var group in groups)
            {
                if (TaxonomyNameRules.Canonical(group.Name).StartsWith(canonical, StringComparison.Ordinal)) return group.Id;
            }
        }

        return null;
    }
}
