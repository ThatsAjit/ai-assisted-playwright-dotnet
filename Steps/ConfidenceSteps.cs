using System.Text.RegularExpressions;
using HotelTests.Support;
using NUnit.Framework;
using Reqnroll;

namespace HotelTests.Steps;

/// <summary>Heal confidence, the review threshold, strict mode and the failure triage text.</summary>
[Binding]
public sealed class ConfidenceSteps
{
    private readonly ScenarioState _state;
    private Exception? _refusal;
    private string _triage = "";

    public ConfidenceSteps(ScenarioState state)
    {
        _state = state;
    }

    private static SelfHealingLocators.HealEvent Latest()
    {
        var events = SelfHealingLocators.ScenarioEvents;
        Assert.That(events, Is.Not.Empty, "No heal was recorded in this scenario");
        return events[^1];
    }

    private string Report() => File.ReadAllText(_state.HealReportPath!);

    [Given("the heal cache is cleared")]
    public void GivenTheHealCacheIsCleared() => SelfHealingLocators.Forget();

    [Given("heals below a confidence of {int} need review")]
    public void GivenHealsBelowAConfidenceOfNeedReview(int min) => SelfHealingLocators.Review(min, false);

    [Given("heals below a confidence of {int} are refused")]
    public void GivenHealsBelowAConfidenceOfAreRefused(int min) => SelfHealingLocators.Review(min, true);

    [When("I try to fill the contact name {string} through the legacy locator")]
    public async Task WhenITryToFillTheContactNameThroughTheLegacyLocator(string name)
    {
        try
        {
            await _state.RequireHome().TypeContactNameWithLegacyLocatorAsync(name);
        }
        catch (SelfHealingLocators.HealRejectedException e)
        {
            _refusal = e;
        }
    }

    [When("a failure {string} is triaged for the scenario {string}")]
    public async Task WhenAFailureIsTriagedForTheScenario(string error, string scenario) =>
        _triage = await FailureTriage.DiagnoseAsync(scenario, error + "\n   at Some.Step() in Step.cs:line 1", _state.Page);

    [Then("the latest heal has a confidence between {int} and {int}")]
    public void ThenTheLatestHealHasAConfidenceBetween(int min, int max)
    {
        var e = Latest();
        Assert.That(e.Confidence, Is.InRange(min, max), e.Describe());
        Assert.That(e.Matches, Is.GreaterThanOrEqualTo(1), "Matching elements");
    }

    [Then("the latest heal is labelled high, medium or low to match its score")]
    public void ThenTheLatestHealIsLabelledToMatchItsScore()
    {
        var e = Latest();
        Assert.That(e.Label, Is.EqualTo(e.Confidence >= 75 ? "high" : e.Confidence >= 50 ? "medium" : "low"), e.Describe());
    }

    /// <summary>Offline the heuristic's score is known exactly; online Claude decides, so only the single-match rule is checked.</summary>
    [Then("the latest heal is rated {string} when the heuristic decided it")]
    public void ThenTheLatestHealIsRatedWhenTheHeuristicDecidedIt(string label)
    {
        var e = Latest();
        if (e.Source == "heuristic")
        {
            Assert.That(e.Label, Is.EqualTo(label), e.Describe());
        }
    }

    [Then("the latest heal is rated high only if it matched a single element")]
    public void ThenTheLatestHealIsRatedHighOnlyIfItMatchedASingleElement()
    {
        var e = Latest();
        Assert.That(e.Matches == 1 || e.Label != "high", Is.True, e.Describe());
    }

    [Then("the heal report has a {string} column")]
    public void ThenTheHealReportHasAColumn(string column)
    {
        var report = Report();
        Assert.That(report.Split('\n').Any(l => l.StartsWith("| # |") && l.Contains($"| {column} |")), Is.True, $"Column {column} in:\n{report}");
    }

    [Then("the heal report counts the heals needing review below {int}")]
    public void ThenTheHealReportCountsTheHealsNeedingReviewBelow(int min)
    {
        var report = Report();
        var m = Regex.Match(report, $@"Heals needing review \(confidence below {min}\): (\d+)");
        Assert.That(m.Success, Is.True, "Review line in report:\n" + report);
        Assert.That(int.Parse(m.Groups[1].Value), Is.EqualTo(SelfHealingLocators.NeedingReview.Count), "Heals needing review");
    }

    [Then("the heal report lists the latest heal under Needs review")]
    public void ThenTheHealReportListsTheLatestHealUnderNeedsReview()
    {
        var report = Report();
        var start = report.IndexOf("## Needs review", StringComparison.Ordinal);
        var section = report[start..report.IndexOf("## Suggested", StringComparison.Ordinal)];
        var e = Latest();
        Assert.That(section, Does.Contain($"- `{e.Original}` -> `"), "Needs review section");
        Assert.That(section, Does.Contain($"scored {e.Confidence} ({e.Label})"), "Needs review section");
    }

    [Then("the heal is refused with a message containing {string}")]
    public void ThenTheHealIsRefusedWithAMessageContaining(string text)
    {
        Assert.That(_refusal, Is.Not.Null, "The heal was used instead of being refused");
        Assert.That(_refusal!.Message, Does.Contain(text));
    }

    [Then("the heal cache holds no replacement for {string}")]
    public void ThenTheHealCacheHoldsNoReplacementFor(string original) =>
        Assert.That(SelfHealingLocators.IsHealed(original), Is.False, "Cached replacement for " + original);

    [Then("the triage names the scenario {string} and quotes the error {string}")]
    public void ThenTheTriageNamesTheScenarioAndQuotesTheError(string scenario, string error)
    {
        if (AiAssistant.IsOnline)
        {
            Assert.That(_triage, Does.StartWith("### AI failure triage (Claude)"));
            return;
        }
        Assert.That(_triage, Does.StartWith("### Failure triage (offline summary)"));
        Assert.That(_triage, Does.Contain($"- Scenario: {scenario}\n"));
        Assert.That(_triage, Does.Contain($"- Error: {error}\n"), "Only the first line of the error is quoted");
    }

    [Then("the triage names the page that was open")]
    public void ThenTheTriageNamesThePageThatWasOpen()
    {
        if (AiAssistant.IsOnline)
        {
            return;
        }
        Assert.That(_triage, Does.Contain($"- URL: {_state.Page.Url}\n"));
        Assert.That(_triage.Split('\n').Any(l => l.StartsWith("- Page title: ") && l.Length > "- Page title: ".Length), Is.True, _triage);
    }
}
