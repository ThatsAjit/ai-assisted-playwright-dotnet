@confidence
Feature: Heal confidence, review threshold and strict mode
  As an automation engineer
  I want every healed selector scored, weak heals listed for review and, when I ask for it, refused
  So that self-healing never hides a wrong element behind a green run

  Background:
    Given I open the hotel site
    And the heal cache is cleared

  Scenario: A healed locator carries a confidence score and a label
    When I fill the contact name "Jane Doe" through the legacy locator
    Then the latest heal has a confidence between 1 and 100
    And the latest heal is labelled high, medium or low to match its score

  Scenario: A replacement that matches exactly one element is rated high
    When I fill the contact name "Jane Doe" through the legacy locator
    Then the latest heal is rated "high" when the heuristic decided it
    And the latest heal is rated high only if it matched a single element

  Scenario: A replacement that matches several elements is never rated high
    When I open the first room through the legacy Book now locator
    Then the booking page shows the room name and description
    And the latest heal is rated "medium" when the heuristic decided it
    And the latest heal is rated high only if it matched a single element

  Scenario: The heal report shows the confidence of every heal and counts those needing review
    When I fill the contact name "Jane Doe" through the legacy locator
    And the heal report is written
    Then the heal report has a "Confidence" column
    And the heal report has a "Matches" column
    And the heal report counts the heals needing review below 50

  Scenario: Raising the review threshold lists the heal under Needs review
    Given heals below a confidence of 101 need review
    When I fill the contact name "Jane Doe" through the legacy locator
    And the heal report is written
    Then the heal report counts the heals needing review below 101
    And the heal report lists the latest heal under Needs review

  Scenario: Strict mode refuses a heal below the threshold
    Given heals below a confidence of 101 are refused
    When I try to fill the contact name "Jane Doe" through the legacy locator
    Then the heal is refused with a message containing "below the required confidence 101"
    And 0 locators were healed in this scenario
    And the heal cache holds no replacement for "#contact-name-legacy"

  Scenario: Strict mode uses a heal at or above the threshold
    Given heals below a confidence of 1 are refused
    When I fill the contact name "Jane Doe" through the legacy locator
    Then 1 locator was healed in this scenario
    And the heal cache holds a replacement for "#contact-name-legacy"

  Scenario: The failure triage names the scenario, the error and the page
    When a failure "Expected 2 rooms but found 3" is triaged for the scenario "Rooms are listed"
    Then the triage names the scenario "Rooms are listed" and quotes the error "Expected 2 rooms but found 3"
    And the triage names the page that was open
