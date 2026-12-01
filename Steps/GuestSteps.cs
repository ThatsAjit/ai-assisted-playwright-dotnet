using HotelTests.Pages;
using HotelTests.Support;
using NUnit.Framework;
using Reqnroll;
using static Microsoft.Playwright.Assertions;

namespace HotelTests.Steps;

[Binding]
public sealed class GuestSteps
{
    private readonly ScenarioState _state;

    public GuestSteps(ScenarioState state)
    {
        _state = state;
    }

    [Given("I open the hotel site")]
    public async Task GivenIOpenTheHotelSite()
    {
        _state.Home = await new HomePage(_state.Page).OpenAsync();
    }

    /// <summary>
    /// Picks a stay well in the future so it does not clash with other people using the shared demo:
    /// the check-in moves with the clock between 120 and 270 days ahead.
    /// </summary>
    [Given("I open the booking page of the first room for a stay of {int} nights")]
    public async Task GivenIOpenTheBookingPageOfTheFirstRoomForAStayOfNights(int nights)
    {
        var checkin = DateOnly.FromDateTime(DateTime.Today).AddDays((int)(120 + DateTimeOffset.UtcNow.ToUnixTimeSeconds() % 150));
        var checkout = checkin.AddDays(nights);
        _state.Checkin = checkin;
        _state.Checkout = checkout;
        var roomId = await _state.RequireHome().FirstRoomIdAsync();
        _state.Booking = await _state.RequireHome().OpenBookingAsync(roomId, checkin.ToString("yyyy-MM-dd"), checkout.ToString("yyyy-MM-dd"));
    }

    [When("I click Reserve Now")]
    public Task WhenIClickReserveNow() => _state.RequireBooking().ClickReserveNowAsync();

    [When("I enter the guest details:")]
    public Task WhenIEnterTheGuestDetails(DataTable table) => _state.RequireBooking().FillGuestDetailsAsync(ScenarioState.KeyValues(table));

    [When("I confirm the reservation")]
    public Task WhenIConfirmTheReservation() => _state.RequireBooking().ConfirmAsync();

    [When("I cancel the reservation form")]
    public Task WhenICancelTheReservationForm() => _state.RequireBooking().CancelAsync();

    [When("I send a message:")]
    public async Task WhenISendAMessage(DataTable table)
    {
        await (await _state.RequireHome().FillContactFormAsync(ScenarioState.KeyValues(table))).SubmitContactFormAsync();
    }

    [When("I submit the contact form empty")]
    public Task WhenISubmitTheContactFormEmpty() => _state.RequireHome().SubmitContactFormAsync();

    [Then("at least {int} room is listed")]
    public async Task ThenAtLeastRoomIsListed(int min)
    {
        Assert.That(await _state.RequireHome().RoomCountAsync(), Is.GreaterThanOrEqualTo(min), "Rooms listed");
    }

    [Then("every room shows a price per night and a Book now link")]
    public async Task ThenEveryRoomShowsAPricePerNightAndABookNowLink()
    {
        var home = _state.RequireHome();
        Assert.That(await home.RoomCardTextsAsync(), Has.All.Contains("per night"));
        Assert.That(await home.BookNowLinksAsync(), Has.All.Contains("/reservation/"));
    }

    [Then("every Book now link includes check-in and check-out dates")]
    public async Task ThenEveryBookNowLinkIncludesCheckInAndCheckOutDates()
    {
        Assert.That(await _state.RequireHome().BookNowLinksAsync(), Has.All.Match(@"checkin=\d{4}-\d{2}-\d{2}.*checkout=\d{4}-\d{2}-\d{2}"));
    }

    [Then("the booking page shows the room name and description")]
    public async Task ThenTheBookingPageShowsTheRoomNameAndDescription()
    {
        var page = _state.RequireBooking();
        Assert.That(await page.RoomTitleAsync(), Is.Not.Empty, "Room title");
        Assert.That(await page.HasDescriptionAsync(), Is.True, "Room Description section");
    }

    [Then("the price summary shows {int} nights")]
    public async Task ThenThePriceSummaryShowsNights(int nights)
    {
        Assert.That(await _state.RequireBooking().PriceSummaryAsync(), Does.Contain($"x {nights} nights"));
    }

    [Then("I see {string}")]
    public Task ThenISee(string text) => Expect(_state.Page.Locator("body")).ToContainTextAsync(text);

    [Then("the confirmation shows the chosen dates")]
    public async Task ThenTheConfirmationShowsTheChosenDates()
    {
        var confirmation = await _state.RequireBooking().ConfirmationTextAsync();
        Assert.Multiple(() =>
        {
            Assert.That(confirmation, Does.Contain(_state.RequireCheckin().ToString("yyyy-MM-dd")));
            Assert.That(confirmation, Does.Contain(_state.Checkout!.Value.ToString("yyyy-MM-dd")));
        });
    }

    [Then("the booking errors include:")]
    public async Task ThenTheBookingErrorsInclude(DataTable table)
    {
        var errors = await _state.RequireBooking().ErrorsAsync();
        foreach (var e in ScenarioState.Column(table))
        {
            Assert.That(errors, Does.Contain(e));
        }
    }

    [Then("the contact errors include:")]
    public async Task ThenTheContactErrorsInclude(DataTable table)
    {
        var errors = await _state.RequireHome().ContactErrorsAsync();
        foreach (var e in ScenarioState.Column(table))
        {
            Assert.That(errors, Does.Contain(e));
        }
    }

    [Then("the guest details form is hidden")]
    public async Task ThenTheGuestDetailsFormIsHidden()
    {
        Assert.That(await _state.RequireBooking().IsGuestFormVisibleAsync(), Is.False, "Guest form hidden");
    }

    [Then("the Reserve Now button is shown")]
    public async Task ThenTheReserveNowButtonIsShown()
    {
        Assert.That(await _state.RequireBooking().IsReserveNowVisibleAsync(), Is.True, "Reserve Now shown");
    }
}
