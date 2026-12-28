@PeopleIdentity
Feature: Add a person with an identity document

Scenario: A school in Pakistan can choose the CNIC when it adds a person
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the add person form
    Then the person form identity document choices include "CNIC (Pakistan)"

Scenario: A CNIC in the wrong format is refused on the person form
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the add person form
    And the school administrator enters the person identity document "CNIC (Pakistan)" with the number "12345"
    Then the person form identity number shows the format error
