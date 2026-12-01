using System.Text;
using System.Text.RegularExpressions;
using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Enums;

namespace MerajAndisheh.Core.Services;

/// <summary>
/// تجزیه‌گر قطعی «ورود هوشمند» (بخش ۷.۴ سند): خروجی هوش مصنوعی را با قالب
/// «[عنوان] ... [خلاصه] ... [منابع] - عنوان | نشانی | توضیح ... [متن] ...» می‌خواند. هیچ حدسی نمی‌زند و به هیچ سرویسی وصل نیست.
/// تحمل‌پذیر است نسبت به: فاصله‌ی اضافه، ارقام فارسی و عربی، «ي/ك» عربی، نیم‌فاصله و فاصله در نام بخش‌ها،
/// علامت :، پررنگ‌های Markdown و پیچیدن کل خروجی در ```.
/// قاعده: بخش [متن] باید آخرین بخش باشد؛ هر چیز بعد از آن متن مقاله حساب می‌شود (تا «[1]» و مانند آن داخل متن بخش نشود).
/// بخش‌های ناشناخته نادیده گرفته می‌شود و هشدار می‌دهد. فقط نبودِ عنوان یا قالبِ ناشناخته «خطا» است و جلوی ساخت را می‌گیرد.
/// </summary>
public static partial class SmartImportParser
{
    /// <summary>سقف طول متن چسبانده‌شده (کمی بیشتر از سقف متن مقاله).</summary>
    public const int MaxInputLength = ContentLimits.BodyMaxLength + 100_000;

    private const int MaxMinutes = ContentLimits.ReadWatchMaxMinutes;

    // [برچسب] در ابتدای خط (با * و # و > و فاصله‌ی اختیاری پیش از آن)، که بعدش «(» نباشد (لینک Markdown نیست)
    [GeneratedRegex("^[\\s*_#>]*\\[([^\\]\\n]{1,40})\\](?!\\()[*_]*\\s*[:：]?\\s*(.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex Marker();

    [GeneratedRegex("^```[\\w-]*\\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex Fence();

    [GeneratedRegex("^\\s*(?:[-•*·]|\\d{1,3}[.)])\\s*", RegexOptions.CultureInvariant)]
    private static partial Regex ListPrefix();

    [GeneratedRegex("^\\[([^\\]]+)\\]\\((https?://[^)\\s]+)\\)$", RegexOptions.CultureInvariant)]
    private static partial Regex MarkdownLink();

    [GeneratedRegex("\\d+", RegexOptions.CultureInvariant)]
    private static partial Regex Digits();

    public static SmartImportParseResult Parse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return SmartImportParseResult.Fail(new SmartImportIssue(SmartImportIssueCode.EmptyInput));
        if (input.Length > MaxInputLength) return SmartImportParseResult.Fail(new SmartImportIssue(SmartImportIssueCode.InputTooLong));

        var warnings = new List<SmartImportIssue>();
        var sections = Scan(ArabicLettersToPersian(input), warnings);

        // ---- عنوان (الزامی)
        var title = CleanValue(Joined(sections, SmartImportSection.Title, " "));
        if (title.Length == 0) return SmartImportParseResult.Fail(new SmartImportIssue(SmartImportIssueCode.TitleMissing));

        // ---- قالب
        var format = ContentFormat.Article;
        var formatText = CleanValue(Joined(sections, SmartImportSection.Format, " "));
        if (formatText.Length == 0)
        {
            warnings.Add(new SmartImportIssue(SmartImportIssueCode.FormatMissing));
        }
        else if (formatText.Contains('|') || !TryResolveFormat(formatText, out format))
        {
            return SmartImportParseResult.Fail(new SmartImportIssue(SmartImportIssueCode.FormatUnknown, formatText));
        }

        // ---- خلاصه
        var summary = CleanValue(Joined(sections, SmartImportSection.Summary, " "));

        // ---- فهرست‌ها
        var topicPaths = ParseTopicPaths(Joined(sections, SmartImportSection.Topics, ";"));
        var tags = SplitList(Joined(sections, SmartImportSection.Tags, ","), ',', '،', ';', '؛', '\n');
        var people = SplitList(Joined(sections, SmartImportSection.People, ";"), ';', '؛', '\n', ',', '،');
        var ageGroups = SplitList(Joined(sections, SmartImportSection.AgeGroups, ","), ',', '،', ';', '؛', '/', '|', '\n');

        var impact = CleanValue(Joined(sections, SmartImportSection.Impact, " "));

        var minutes = ParseMinutes(Joined(sections, SmartImportSection.Minutes, " "), warnings);
        var sources = ParseSources(sections.GetValueOrDefault(SmartImportSection.Sources), warnings);

        var body = string.Join("\n", sections.GetValueOrDefault(SmartImportSection.Body) ?? []).Trim();

        var data = new SmartImportData(
            title,
            summary.Length == 0 ? null : summary,
            format,
            topicPaths,
            tags,
            people,
            ageGroups,
            impact.Length == 0 ? null : impact,
            minutes,
            sources,
            body.Length == 0 ? null : PlainTextHtml.ToHtml(body));

        return new SmartImportParseResult(data, [], warnings);
    }

    /// <summary>«ي/ى» و «ك» عربی در همه‌ی متن به «ی» و «ک» فارسی تبدیل می‌شود تا ذخیره‌ی داده یکدست باشد.</summary>
    private static string ArabicLettersToPersian(string text)
        => text.Replace('\u064A', '\u06CC').Replace('\u0649', '\u06CC').Replace('\u0643', '\u06A9');

    // ------------------------------------------------------------------ اسکن بخش‌ها

    private static Dictionary<SmartImportSection, List<string>> Scan(string input, List<SmartImportIssue> warnings)
    {
        var text = input.TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = StripOuterFence(text.Split('\n').ToList());

        var sections = new Dictionary<SmartImportSection, List<string>>();
        SmartImportSection? current = null;
        var inBody = false;

        foreach (var line in lines)
        {
            if (inBody)
            {
                sections[SmartImportSection.Body].Add(line);
                continue;
            }

            var marker = Marker().Match(line);
            if (marker.Success)
            {
                var label = marker.Groups[1].Value.Trim();
                var rest = marker.Groups[2].Value;

                if (!SmartImportSections.TryGetSection(label, out var section))
                {
                    warnings.Add(new SmartImportIssue(SmartImportIssueCode.UnknownSection, label));
                    current = null;
                    continue;
                }

                if (sections.ContainsKey(section))
                {
                    warnings.Add(new SmartImportIssue(SmartImportIssueCode.DuplicateSection, label));
                    current = null;
                    continue;
                }

                sections[section] = [];
                current = section;
                if (rest.Trim().Length > 0) sections[section].Add(rest);
                if (section == SmartImportSection.Body) inBody = true;
                continue;
            }

            if (current is not null) sections[current.Value].Add(line);
        }

        return sections;
    }

    /// <summary>اگر کل خروجی داخل ``` پیچیده شده باشد، خط‌های ``` ابتدا و انتها برداشته می‌شود.</summary>
    private static List<string> StripOuterFence(List<string> lines)
    {
        var first = lines.FindIndex(l => l.Trim().Length > 0);
        var last = lines.FindLastIndex(l => l.Trim().Length > 0);
        if (first < 0) return lines;

        if (Fence().IsMatch(lines[first].Trim())) lines[first] = string.Empty;
        if (last != first && Fence().IsMatch(lines[last].Trim())) lines[last] = string.Empty;
        return lines;
    }

    private static string Joined(Dictionary<SmartImportSection, List<string>> sections, SmartImportSection section, string separator)
        => sections.TryGetValue(section, out var lines)
            ? string.Join(separator, lines.Where(l => l.Trim().Length > 0))
            : string.Empty;

    // ------------------------------------------------------------------ مقدارها

    /// <summary>فاصله‌ی اضافه، ** و « » و نقل‌قول دور مقدار را برمی‌دارد و فاصله‌ها را یکی می‌کند.</summary>
    private static string CleanValue(string text)
        => TaxonomyNameRules.Clean(text).Trim('*', '_', '"', '«', '»', '“', '”', '#', ' ');

    private static bool TryResolveFormat(string text, out ContentFormat format)
    {
        if (SmartImportSections.TryGetFormat(text, out format)) return true;

        // «مقاله (متنی)» یا «ویدیو، کوتاه»: اولین کلمه‌ی شناخته‌شده
        foreach (var token in text.Split([' ', '(', ')', ',', '،', ':', '-', '/'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (SmartImportSections.TryGetFormat(token, out format)) return true;
        }

        format = default;
        return false;
    }

    private static List<IReadOnlyList<string>> ParseTopicPaths(string text)
    {
        var result = new List<IReadOnlyList<string>>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var part in text.Split([';', '؛', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var segments = ListPrefix().Replace(part, string.Empty)
                .Split(['>', '›', '»', '←', '→', '＞'], StringSplitOptions.RemoveEmptyEntries)
                .Select(CleanValue)
                .Where(s => s.Length > 0)
                .ToList();

            if (segments.Count == 0) continue;

            var key = string.Join(">", segments.Select(TaxonomyNameRules.Canonical));
            if (seen.Add(key)) result.Add(segments);
        }

        return result;
    }

    private static List<string> SplitList(string text, params char[] separators)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var part in text.Split(separators, StringSplitOptions.RemoveEmptyEntries))
        {
            var value = CleanValue(ListPrefix().Replace(part, string.Empty)).TrimStart('#').Trim();
            if (value.Length > 0 && seen.Add(TaxonomyNameRules.Canonical(value))) result.Add(value);
        }

        return result;
    }

    private static int? ParseMinutes(string text, List<SmartImportIssue> warnings)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        var match = Digits().Match(DigitNormalizer.ToLatin(text));
        if (match.Success && int.TryParse(match.Value, out var value) && value is >= 0 and <= MaxMinutes) return value;

        warnings.Add(new SmartImportIssue(SmartImportIssueCode.MinutesInvalid, CleanValue(text)));
        return null;
    }

    private static List<SmartImportSourceLine> ParseSources(List<string>? lines, List<SmartImportIssue> warnings)
    {
        var result = new List<SmartImportSourceLine>();
        if (lines is null) return result;

        foreach (var rawLine in lines)
        {
            if (rawLine.Trim().Length == 0) continue;

            var line = ListPrefix().Replace(rawLine, string.Empty);
            var parts = line.Split(['|', '｜']).Select(p => p.Trim()).ToList();

            var title = CleanValue(parts[0]);
            string? url = null;
            var urlText = parts.Count > 1 ? parts[1] : string.Empty;

            // [عنوان](نشانی) به سبک Markdown
            var link = MarkdownLink().Match(title);
            if (link.Success)
            {
                title = CleanValue(link.Groups[1].Value);
                if (urlText.Length == 0) urlText = link.Groups[2].Value;
            }

            if (title.Length == 0)
            {
                warnings.Add(new SmartImportIssue(SmartImportIssueCode.SourceTitleMissing, line.Trim()));
                continue;
            }

            if (urlText.Length > 0)
            {
                if (ExternalLinkRules.TryNormalize(urlText, out var normalized)) url = normalized;
                else warnings.Add(new SmartImportIssue(SmartImportIssueCode.SourceUrlInvalid, title));
            }

            var note = parts.Count > 2 ? CleanValue(string.Join(" | ", parts.Skip(2))) : string.Empty;
            result.Add(new SmartImportSourceLine(title, url, note.Length == 0 ? null : note));
        }

        return result;
    }
}
