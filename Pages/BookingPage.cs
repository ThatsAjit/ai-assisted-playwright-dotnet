using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace HotelTests.Pages;

/// <summary>Room booking page (/reservation/{id}?checkin=...&amp;checkout=...): details, calendar, price summary, guest form.</summary>
public class BookingPage : BasePage
{
    public BookingPage(IPage page) : base(page)
    {
    }

    private ILocator Title => Page.Locator("h1").First;
    private ILocator DescriptionHeading => Page.Locator("h2, h3").Filter(new() { HasText = "Room Description" });
    private ILocator PriceSummaryCard => Page.Locator("div.card").Filter(new() { HasText = "Price Summary" }).First;
    public ILocator ReserveNowButton => Page.GetByRole(AriaRole.Button, new() { Name = "Reserve Now", Exact = true });
    private ILocator CancelButton => Page.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true });
    public ILocator FirstName => Page.Locator("input[name='firstname']");
    private ILocator LastName => Page.Locator("input[name='lastname']");
    private ILocator Email => Page.Locator("input[name='email']");
    private ILocator Phone => Page.Locator("input[name='phone']");
    public ILocator Errors => Page.Locator(".alert-danger");
    public ILocator Confirmed => Page.Locator("h1, h2, h3, h4").Filter(new() { HasText = "Booking Confirmed" });

    public async Task<BookingPage> WaitForLoadAsync()
    {
        await Title.WaitForAsync();
        await ReserveNowButton.First.WaitForAsync();
        return this;
    }

    public async Task<string> RoomTitleAsync() => (await Title.InnerTextAsync()).Trim();

    public async Task<bool> HasDescriptionAsync() => await DescriptionHeading.CountAsync() > 0;

    public async Task<string> PriceSummaryAsync() => await PriceSummaryCard.InnerTextAsync();

    /// <summary>Opens the guest details form (the button is labelled Reserve Now both before and inside the form).</summary>
    public async Task<BookingPage> ClickReserveNowAsync()
    {
        await ReserveNowButton.First.ClickAsync();
        await FirstName.WaitForAsync();
        return this;
    }

    /// <summary>Keys: first name, last name, e-mail, phone.</summary>
    public async Task<BookingPage> FillGuestDetailsAsync(IReadOnlyDictionary<string, string> form)
    {
        if (form.TryGetValue("first name", out var first)) await FirstName.FillAsync(first);
        if (form.TryGetValue("last name", out var last)) await LastName.FillAsync(last);
        if (form.TryGetValue("e-mail", out var email)) await Email.FillAsync(email);
        if (form.TryGetValue("phone", out var phone)) await Phone.FillAsync(phone);
        return this;
    }

    /// <summary>Submits the guest form; either a confirmation or a validation box follows.</summary>
    public async Task<BookingPage> ConfirmAsync()
    {
        await ReserveNowButton.First.ClickAsync();
        await Confirmed.Or(Errors).First.WaitForAsync();
        return this;
    }

    public async Task<BookingPage> CancelAsync()
    {
        await CancelButton.ClickAsync();
        await Expect(FirstName).ToHaveCountAsync(0);
        return this;
    }

    public Task<bool> IsGuestFormVisibleAsync() => FirstName.IsVisibleAsync();

    public Task<bool> IsReserveNowVisibleAsync() => ReserveNowButton.First.IsVisibleAsync();

    /// <summary>Text of the confirmation card, which includes "Booking Confirmed" and the dates.</summary>
    public async Task<string> ConfirmationTextAsync() =>
        await Confirmed.First.Locator("xpath=./ancestor::div[contains(@class,'card')][1]").InnerTextAsync();

    public async Task<IReadOnlyList<string>> ErrorsAsync()
    {
        await Errors.First.WaitForAsync();
        return (await Errors.First.InnerTextAsync()).Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
    }
}
