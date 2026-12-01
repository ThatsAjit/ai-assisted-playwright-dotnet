@booking
Feature: Room booking
  As a guest
  I want to reserve a room for chosen dates
  So that my stay is confirmed

  Background:
    Given I open the hotel site
    And I open the booking page of the first room for a stay of 2 nights

  Scenario: The booking page shows the room, the calendar and the price summary
    Then the booking page shows the room name and description
    And the price summary shows 2 nights

  Scenario: Reserving with guest details confirms the booking for the chosen dates
    When I click Reserve Now
    And I enter the guest details:
      | first name | Jane                 |
      | last name  | Doe                  |
      | e-mail     | jane.doe@example.com |
      | phone      | 01234567890          |
    And I confirm the reservation
    Then I see "Booking Confirmed"
    And the confirmation shows the chosen dates

  Scenario: Reserving without guest details shows validation errors
    When I click Reserve Now
    And I confirm the reservation
    Then the booking errors include:
      | Firstname should not be blank |
      | Lastname should not be blank  |

  Scenario: Cancelling the reservation form returns to the calendar
    When I click Reserve Now
    And I cancel the reservation form
    Then the guest details form is hidden
    And the Reserve Now button is shown
