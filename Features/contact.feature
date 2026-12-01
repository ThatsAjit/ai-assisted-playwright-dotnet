@contact
Feature: Contact form
  As a guest
  I want to send the hotel a message
  So that I can ask about my stay

  Scenario: Submitting the contact form thanks the sender
    Given I open the hotel site
    When I send a message:
      | name    | Jane Doe                                                           |
      | e-mail  | jane.doe@example.com                                               |
      | phone   | 01234567890                                                        |
      | subject | BDD enquiry                                                        |
      | message | This is a test enquiry from the BDD suite, at least twenty chars. |
    Then I see "Thanks for getting in touch Jane Doe!"
    And I see "BDD enquiry"

  Scenario: Submitting an empty contact form shows validation errors
    Given I open the hotel site
    When I submit the contact form empty
    Then the contact errors include:
      | Name may not be blank    |
      | Email may not be blank   |
      | Phone may not be blank   |
      | Subject may not be blank |
      | Message may not be blank |
