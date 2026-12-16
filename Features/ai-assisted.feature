@ai
Feature: AI-assisted execution
  As an automation engineer
  I want broken locators repaired at run time and failures explained
  So that UI drift costs less maintenance

  Background:
    Given I open the hotel site

  Scenario: A Book now link whose locator no longer matches is healed and the booking opens
    When I open the first room through the legacy Book now locator
    Then the booking page shows the room name and description
    And 1 locator was healed in this scenario
    And the healed locator for "Book now link of a room card" was decided by Claude or the heuristic

  Scenario: Two broken contact-form locators are healed or served from cache and the form still validates
    When I fill the contact name "Jane Doe" through the legacy locator
    And I submit the contact form through the legacy locator
    Then the contact errors include:
      | Subject must be between 5 and 100 characters. |
    And at most 2 locators were healed in this scenario
    And the heal cache holds a replacement for "#contact-name-legacy"
    And the heal cache holds a replacement for "button#contact-submit-legacy"

  Scenario: A healed locator is cached and reused instead of being healed again
    When I fill the contact name "Jane" through the legacy locator
    And I fill the contact name "Jane Doe" through the legacy locator
    Then at most 1 locator was healed in this scenario
    And the heal cache holds a replacement for "#contact-name-legacy"

  Scenario: The heal report lists every selector healed so far in the run with a fix suggestion
    When I fill the contact name "Jane Doe" through the legacy locator
    And the heal report is written
    Then the heal report file exists
    And the heal report counts at least 1 healed selector
    And the heal report suggests replacing "#contact-name-legacy"
