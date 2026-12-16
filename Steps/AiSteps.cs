using HotelTests.Support;
using NUnit.Framework;
using Reqnroll;

namespace HotelTests.Steps;

/// <summary>Steps that exercise the AI-assisted parts of the framework.</summary>
[Binding]
public sealed class AiSteps
{
    private readonly ScenarioState _state;

    public AiSteps(ScenarioState state)
    {
        _state = state;
    }

    [When("I open the first room through the legacy Book now locator")]
    public async Task WhenIOpenTheFirstRoomThroughTheLegacyBookNowLocator()
    {
        _state.Booking = await _state.RequireHome().OpenFirstRoomWithLegacyLocatorAsync();
    }

    [When("I fill the contact name {string} through the legacy locator")]
    public Task WhenIFillTheContactNameThroughTheLegacyLocator(string name) =>
        _state.RequireHome().TypeContactNameWithLegacyLocatorAsync(name);

    [When("I submit the contact form through the legacy locator")]
    public Task WhenISubmitTheContactFormThroughTheLegacyLocator() =>
        _state.RequireHome().SubmitContactFormWithLegacyLocatorAsync();

    [Then("{int} locator(s) was/were healed in this scenario")]
    public void ThenLocatorsWereHealedInThisScenario(int expected)
    {
        var events = SelfHealingLocators.ScenarioEvents;
        Assert.That(events, Has.Count.EqualTo(expected), "Healed locators: " + string.Join("; ", events.Select(e => e.Describe())));
    }

    [Then("at most {int} locator(s) was/were healed in this scenario")]
    public void ThenAtMostLocatorsWereHealedInThisScenario(int max)
    {
        var events = SelfHealingLocators.ScenarioEvents;
        Assert.That(events.Count, Is.LessThanOrEqualTo(max), "Healed locators: " + string.Join("; ", events.Select(e => e.Describe())));
    }

    [Then("the heal cache holds a replacement for {string}")]
    public void ThenTheHealCacheHoldsAReplacementFor(string original) =>
        Assert.That(SelfHealingLocators.IsHealed(original), Is.True, "Cached replacement for " + original);

    [Then("the healed locator for {string} was decided by Claude or the heuristic")]
    public void ThenTheHealedLocatorWasDecidedByClaudeOrTheHeuristic(string intent)
    {
        var e = SelfHealingLocators.ScenarioEvents.FirstOrDefault(x => x.Intent == intent)
                ?? throw new AssertionException("No heal recorded for intent: " + intent);
        Assert.That(e.Source, Is.EqualTo(AiAssistant.IsOnline ? "claude" : "heuristic"), e.Describe());
        Assert.That(e.Healed, Is.Not.EqualTo(e.Original), "Healed locator differs from the original");
    }

    [When("the heal report is written")]
    public void WhenTheHealReportIsWritten() => _state.HealReportPath = HealReport.Write();

    [Then("the heal report file exists")]
    public void ThenTheHealReportFileExists() =>
        Assert.That(File.Exists(_state.HealReportPath), Is.True, "Report at " + _state.HealReportPath);

    [Then("the heal report counts at least {int} healed selector(s)")]
    public void ThenTheHealReportCountsAtLeastHealedSelectors(int min)
    {
        var report = File.ReadAllText(_state.HealReportPath!);
        Assert.That(HealReport.HealedCount(report), Is.GreaterThanOrEqualTo(min), "Healed count in:\n" + report);
    }

    [Then("the heal report suggests replacing {string}")]
    public void ThenTheHealReportSuggestsReplacing(string original)
    {
        var report = File.ReadAllText(_state.HealReportPath!);
        Assert.That(report, Does.Contain($"- Replace `{original}` with `"), "Fix suggestion for " + original);
    }
}
