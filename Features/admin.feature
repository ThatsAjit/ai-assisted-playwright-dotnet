@admin
Feature: Hotel administration
  As the hotel administrator
  I want to sign in and manage rooms
  So that guests can book them

  Scenario: Admin login opens the rooms administration
    Given I open the admin login
    When I log in as the demo admin
    Then I am on the rooms administration
    And at least 1 room is administered
    And the admin menu includes:
      | Rooms    |
      | Report   |
      | Branding |

  Scenario: Admin login with a wrong password stays on the login page
    Given I open the admin login
    When I log in as "admin" with password "wrong-password"
    Then I am still on the admin login

  Scenario: Creating a room adds it to the list
    Given I open the admin login
    And I log in as the demo admin
    When I create a room with a unique number, type "Twin", price 123 and the "WiFi" feature
    Then the room list includes the new room with type "Twin" and price 123

  Scenario: Logging out returns to the front page
    Given I open the admin login
    And I log in as the demo admin
    When I log out
    Then I am on the hotel front page
