@rooms
Feature: Room listing
  As a guest
  I want to see the rooms on offer
  So that I can pick one to book

  Scenario: The home page lists rooms with a nightly price and a booking link
    Given I open the hotel site
    Then at least 1 room is listed
    And every room shows a price per night and a Book now link

  Scenario: The Book now link carries check-in and check-out dates
    Given I open the hotel site
    Then every Book now link includes check-in and check-out dates
