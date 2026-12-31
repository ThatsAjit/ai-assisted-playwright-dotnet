# AI-Assisted Automation Framework (Playwright + C#, Reqnroll BDD, Claude)

[![UI tests](https://github.com/ThatsAjit/ai-assisted-playwright-dotnet/actions/workflows/ui-tests.yml/badge.svg)](https://github.com/ThatsAjit/ai-assisted-playwright-dotnet/actions/workflows/ui-tests.yml)

The [reservation-playwright-dotnet](https://github.com/ThatsAjit/reservation-playwright-dotnet) framework
(Playwright, Reqnroll, NUnit, .NET 8, Page Object Model, Restful Booker hotel demo) extended with an AI
layer built on the official Anthropic C# SDK. The existing page objects, steps and features are
unchanged; the AI layer sits underneath them.

| Capability | What it does | Offline fallback (no API key) |
|---|---|---|
| **Self-healing locators** | When a page-object selector matches nothing, the framework sends the element's *intent* ("Book now link of a room card"), the broken selector and a trimmed DOM to Claude, gets a replacement CSS/XPath back as JSON, verifies it on the page, caches it for the run and writes it to `test-artifacts/ai/heals.json` for review. Every heal is attached to the test as a file and printed in its output. | Conventional candidates built from the intent: exact visible text, `aria-label` / `placeholder` / `title`, form controls by label text, partial `id` / `name` / `data-testid` from the broken selector. |
| **Failure triage** | On a failed scenario the error, URL, visible page text and a DOM excerpt go to Claude, which writes a short Markdown diagnosis (summary, likely cause, evidence, suggested fix, defect vs test vs environment), attached next to the screenshot and trace. | A structured summary of the same facts. |
| **Heal report** | After any scenario that healed something, and on demand from a step, `HealReport` renders the whole run's heals as Markdown in `test-artifacts/ai/heals.md`: a summary (how many, by Claude vs heuristic, AI usage), one table row per heal with intent, original, replacement and reason, and a "suggested page-object fixes" list naming each selector to replace. | Same report; every row is marked `heuristic`. |
| **Heal confidence** | Every healed selector gets a score from 0 to 100 and a label (high, medium, low). A heal below the review threshold is listed under "Needs review" in the heal report; with strict mode on it fails the step with a clear message instead of being used, so a wrong element can never pass silently. | Scored by how the replacement was found (named by the whole intent, by part of it, or only by a word of the broken selector) and lowered when it is ambiguous. |
| **Scenario drafting** | `ScenarioDrafter` (an Explicit NUnit test) turns a plain-English requirement into a `.feature` file that uses **only the step definitions that already exist** (it scans the Steps folder). Drafts land in `Features/drafts/` tagged `@draft`. | Not available: the drafter reports that it needs a key. |

Every scenario's output also carries one line of Claude usage (calls, input/output tokens), or a note
that the run was offline.

## Scenarios (24)

The 12 scenarios of the base framework (rooms, booking, contact, admin) plus:

| Feature (tag) | Scenario |
|---|---|
| ai-assisted (`@ai`) | A Book now link whose locator no longer matches is healed and the booking opens |
| ai-assisted | Two broken contact-form locators are healed or served from cache and the form still validates |
| ai-assisted | A healed locator is cached and reused instead of being healed again |
| ai-assisted | The heal report lists every selector healed so far in the run with a fix suggestion |
| heal-confidence (`@confidence`) | A healed locator carries a confidence score and a label |
| heal-confidence | A replacement that matches exactly one element is rated high |
| heal-confidence | A replacement that matches several elements is never rated high |
| heal-confidence | The heal report shows the confidence of every heal and counts those needing review |
| heal-confidence | Raising the review threshold lists the heal under Needs review |
| heal-confidence | Strict mode refuses a heal below the threshold |
| heal-confidence | Strict mode uses a heal at or above the threshold |
| heal-confidence | The failure triage names the scenario, the error and the page |

The `@ai` scenarios drive `HomePage` through three selectors that are broken on purpose
(`a.btn-book-now-legacy`, `#contact-name-legacy`, `button#contact-submit-legacy`) and assert on the
heal log: what was healed, by whom (Claude when online, heuristic when offline), and that a healed
selector is served from the run cache afterwards. NUnit runs scenarios alphabetically, so the cache
assertions do not depend on order. The heal-report scenario writes the report and checks that it
counts the heal and names the legacy selector to replace.

The `@confidence` scenarios check the score every heal carries (0 to 100, labelled high, medium or low), that the heal report shows it and lists weak heals under "Needs review", and that strict mode refuses a heal below the threshold instead of using it. The last one checks what the failure triage says about a failed scenario.

## Running

Requirements: .NET 8 SDK; Playwright browsers (`pwsh bin/Debug/net8.0/playwright.ps1 install chromium` after the first build).

```powershell
dotnet build; dotnet test
```

With Claude (set the key in the environment, never in a file):

```powershell
$env:ANTHROPIC_API_KEY = "<your key>"; dotnet test --filter "TestCategory=ai"
```

Draft a scenario from a requirement (needs the key):

```powershell
$env:ANTHROPIC_API_KEY = "<your key>"; $env:AI_REQUIREMENT = "A guest books the first room for 3 nights and sees the confirmation"
dotnet test --filter "FullyQualifiedName~ScenarioDrafter"
```

| Setting | Env var | Default |
|---|---|---|
| AI on/off | `AI_ENABLED` | on (still offline without `ANTHROPIC_API_KEY`) |
| Model | `AI_MODEL` | `claude-opus-5-5` |
| DOM size sent | `AI_DOM_MAX_CHARS` | `20000` |
| Heal review threshold | `AI_HEAL_MIN_CONFIDENCE` | `50` |
| Strict heals | `AI_HEAL_STRICT` | `false` (a weak heal is used and listed for review) |
| Browser / headless / base URL / timeouts / trace | as in the base framework (`appsettings.json`, `BASE_URL`, `BROWSER`, `HEADLESS`, `PW_TRACE`) | chromium / true / automationintesting.online |

Artifacts under `bin/<config>/net8.0/test-artifacts/`: `ai/heals.json` (every healed selector of the
run), `ai/heals.md` (the same heals as a readable report with fix suggestions), `ai/<scenario>.heals.txt` and `ai/<scenario>.triage.md` (attached to the test results), plus the
base framework's screenshots and traces on failure.

## Continuous integration

`.github/workflows/ui-tests.yml` builds, installs Chromium and runs the suite on every push. It passes
the `ANTHROPIC_API_KEY` repository secret to the run when one is configured and runs offline
otherwise, so the build is green either way; the `test-artifacts` folder is uploaded with the results.

## Design notes

- `AiAssistant` is the only class that talks to the API (one system + user prompt, text back). Any
  API error returns null and the caller falls back, so the suite never fails *because of* the AI.
- `SelfHealingLocators.FindAsync(page, selector, intent)` is called from page-object methods that opt
  in per selector. The original selector is always tried first, and a cached replacement is dropped
  if the original starts matching again.
- A healed selector is a maintenance signal, not a fix: review `heals.json` and update the page object.
- Only the trimmed page DOM, the intent and the error text are sent to the model.

## Layout

```
HotelTests.csproj                Playwright, Reqnroll.NUnit, NUnit, Anthropic
Support/AiAssistant.cs           Anthropic SDK wrapper, online/offline switch, usage summary
Support/SelfHealingLocators.cs   heal with Claude or heuristics, run cache, heals.json; DomSnapshot
Support/HealReport.cs            Markdown report of the run's heals with fix suggestions (heals.md)
Support/FailureTriage.cs         Markdown diagnosis of a failed scenario
Support/ScenarioDrafter.cs       requirement -> .feature using existing steps (Explicit NUnit test)
Support/Hooks.cs                 browser lifecycle, heal log, screenshot + trace + triage on failure
Pages/HomePage.cs                gains three legacy-selector methods that go through the healer
Steps/AiSteps.cs                 steps for the @ai feature
Features/                        rooms, booking, contact, admin, ai-assisted; drafts/ for generated features
```
