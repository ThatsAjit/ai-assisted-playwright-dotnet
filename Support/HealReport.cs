using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace HotelTests.Support;

/// <summary>
/// Renders everything the self-healing layer did in this run as a Markdown report
/// (test-artifacts/ai/heals.md): a summary, one table row per heal with who decided it and why,
/// and a "suggested page-object fixes" list that names the selector to replace. The JSON cache is for
/// tools; this report is for the engineer who has to decide which heals to turn into real fixes.
/// </summary>
public static class HealReport
{
    public static string ReportPath => Path.Combine(Path.GetDirectoryName(SelfHealingLocators.CachePath)!, "heals.md");

    /// <summary>The report as Markdown, built from the run's heal events and cache.</summary>
    public static string Render()
    {
        var events = SelfHealingLocators.AllRunEvents;
        var cache = SelfHealingLocators.CacheSnapshot;
        var byClaude = events.Count(e => e.Source == "claude");
        var byHeuristic = events.Count - byClaude;

        var md = new StringBuilder();
        md.Append("# Self-healing report\n\n");
        md.Append("Generated ").Append(DateTimeOffset.Now.ToString("yyyy-MM-dd'T'HH:mm:sszzz"));
        md.Append(AiAssistant.IsOnline ? $" · mode: online ({AiAssistant.Model})" : " · mode: offline (heuristics only)");
        md.Append("\n\n## Summary\n\n");
        md.Append($"- Selectors healed in this run: {events.Count} (Claude: {byClaude}, heuristic: {byHeuristic})\n");
        md.Append($"- Replacements cached for the run: {cache.Count}\n");
        var review = SelfHealingLocators.NeedingReview;
        md.Append($"- Heals needing review (confidence below {SelfHealingLocators.MinConfidence}): {review.Count}\n");
        md.Append("- Strict mode: ").Append(SelfHealingLocators.Strict ? "on (a heal below the threshold fails the step)" : "off (a heal below the threshold is used and listed for review)").Append('\n');
        md.Append("- ").Append(AiAssistant.UsageSummary()).Append("\n\n");

        md.Append("## Healed selectors\n\n");
        if (events.Count == 0)
        {
            md.Append("No selector needed healing.\n\n");
        }
        else
        {
            md.Append("| # | Intent | Original selector | Healed selector | Decided by | Confidence | Matches | Reason |\n");
            md.Append("|---|---|---|---|---|---|---|---|\n");
            var n = 0;
            foreach (var e in events)
            {
                md.Append($"| {++n} | {Cell(e.Intent)} | `{Cell(e.Original)}` | `{Cell(e.Healed)}` | {e.Source} | {e.Confidence} ({e.Label}) | {e.Matches} | {Cell(e.Reason)} |\n");
            }
            md.Append('\n');
        }

        md.Append("## Needs review\n\n");
        if (review.Count == 0)
        {
            md.Append("Every heal scored at or above the threshold.\n\n");
        }
        else
        {
            md.Append("These heals scored below the threshold. Check that the replacement is the element the intent describes:\n\n");
            foreach (var e in review)
            {
                md.Append($"- `{Cell(e.Original)}` -> `{Cell(e.Healed)}` scored {e.Confidence} ({e.Label}), {e.Matches} match(es): {Cell(e.Reason)}\n");
            }
            md.Append('\n');
        }

        md.Append("## Suggested page-object fixes\n\n");
        if (cache.Count == 0)
        {
            md.Append("Nothing to fix.\n");
        }
        else
        {
            md.Append("A healed selector is a maintenance signal, not a fix. Replace each original in its page object:\n\n");
            foreach (var (original, healed) in cache)
            {
                md.Append($"- Replace `{Cell(original)}` with `{Cell(healed)}`\n");
            }
        }
        return md.ToString();
    }

    /// <summary>Writes the report and returns its path.</summary>
    public static string Write()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath)!);
            File.WriteAllText(ReportPath, Render());
            TestContext.Progress.WriteLine("Self-healing report written to " + ReportPath);
        }
        catch (IOException e)
        {
            TestContext.Progress.WriteLine($"Could not write the self-healing report: {e.Message}");
        }
        return ReportPath;
    }

    private static string Cell(string? s) => (s ?? "").Replace("|", "\\|").Replace("\n", " ");

    /// <summary>The "healed in this run" count from a rendered report, or -1 when the line is missing.</summary>
    public static int HealedCount(string report)
    {
        var m = Regex.Match(report, @"Selectors healed in this run: (\d+)");
        return m.Success ? int.Parse(m.Groups[1].Value) : -1;
    }
}
