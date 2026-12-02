using HotelTests.Support;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace HotelTests.Pages;

/// <summary>Shady Meadows B&amp;B front page: room cards, availability check and the contact form.</summary>
public class HomePage : BasePage
{
    public HomePage(IPage page) : base(page)
    {
    }

    public ILocator RoomCards => Page.Locator(".room-card");
    private ILocator ContactName => Page.Locator("#name");
    private ILocator ContactEmail => Page.Locator("#email");
    private ILocator ContactPhone => Page.Locator("#phone");
    private ILocator ContactSubject => Page.Locator("#subject");
    private ILocator ContactMessage => Page.Locator("#description");
    private ILocator ContactSubmit => Page.GetByRole(AriaRole.Button, new() { Name = "Submit", Exact = true });
    public ILocator ContactErrors => Page.Locator(".alert-danger");

    // Selectors from an older build of the site that no longer match: used to demonstrate self-healing.
    private const string LegacyBookNow = "a.btn-book-now-legacy";
    private const string LegacyContactName = "#contact-name-legacy";
    private const string LegacyContactSubmit = "button#contact-submit-legacy";

    public async Task<HomePage> OpenAsync()
    {
        await Page.GotoAsync(TestConfig.BaseUrl.TrimEnd('/') + "/");
        await RoomCards.First.WaitForAsync();
        return this;
    }

    public Task<int> RoomCountAsync() => RoomCards.CountAsync();

    /// <summary>Card texts, each expected to mention a "per night" price.</summary>
    public async Task<IReadOnlyList<string>> RoomCardTextsAsync() =>
        (await RoomCards.AllInnerTextsAsync()).Select(t => t.Replace('\n', ' ')).ToList();

    public async Task<IReadOnlyList<string>> BookNowLinksAsync()
    {
        var links = new List<string>();
        foreach (var card in await RoomCards.AllAsync())
        {
            links.Add(await card.Locator("a", new() { HasText = "Book now" }).GetAttributeAsync("href") ?? "");
        }
        return links;
    }

    /// <summary>The room id from the first card's Book now link, e.g. 3 from /reservation/3?checkin=...</summary>
    public async Task<string> FirstRoomIdAsync()
    {
        var href = (await BookNowLinksAsync())[0];
        return System.Text.RegularExpressions.Regex.Match(href, @"/reservation/(\d+)").Groups[1].Value;
    }

    public async Task<BookingPage> OpenBookingAsync(string roomId, string checkin, string checkout)
    {
        await Page.GotoAsync($"{TestConfig.BaseUrl.TrimEnd('/')}/reservation/{roomId}?checkin={checkin}&checkout={checkout}");
        return await new BookingPage(Page).WaitForLoadAsync();
    }

    /// <summary>Opens the first room's booking page through a selector that is broken on purpose, so the framework heals it.</summary>
    public async Task<BookingPage> OpenFirstRoomWithLegacyLocatorAsync()
    {
        var link = await SelfHealingLocators.FindAsync(Page, LegacyBookNow, "Book now link of a room card");
        await link.ClickAsync();
        return await new BookingPage(Page).WaitForLoadAsync();
    }

    /// <summary>Fills the contact name through a broken id, healed from the intent.</summary>
    public async Task<HomePage> TypeContactNameWithLegacyLocatorAsync(string name)
    {
        var field = await SelfHealingLocators.FindAsync(Page, LegacyContactName, "Name field of the contact form (placeholder \"Name\")");
        await field.FillAsync(name);
        return this;
    }

    /// <summary>Submits the contact form through a broken selector, healed from the intent.</summary>
    public async Task<HomePage> SubmitContactFormWithLegacyLocatorAsync()
    {
        var button = await SelfHealingLocators.FindAsync(Page, LegacyContactSubmit, "\"Submit\" button of the contact form");
        await button.ClickAsync();
        return this;
    }

    /// <summary>Keys: name, e-mail, phone, subject, message. Only the keys present are filled.</summary>
    public async Task<HomePage> FillContactFormAsync(IReadOnlyDictionary<string, string> form)
    {
        if (form.TryGetValue("name", out var name)) await ContactName.FillAsync(name);
        if (form.TryGetValue("e-mail", out var email)) await ContactEmail.FillAsync(email);
        if (form.TryGetValue("phone", out var phone)) await ContactPhone.FillAsync(phone);
        if (form.TryGetValue("subject", out var subject)) await ContactSubject.FillAsync(subject);
        if (form.TryGetValue("message", out var message)) await ContactMessage.FillAsync(message);
        return this;
    }

    public async Task<HomePage> SubmitContactFormAsync()
    {
        await ContactSubmit.ClickAsync();
        return this;
    }

    /// <summary>Lines of the red validation box under the contact form.</summary>
    public async Task<IReadOnlyList<string>> ContactErrorsAsync()
    {
        await ContactErrors.First.WaitForAsync();
        return (await ContactErrors.First.InnerTextAsync()).Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
    }

    public Task WaitForTextAsync(string text) =>
        Expect(Page.Locator("body")).ToContainTextAsync(text);
}
