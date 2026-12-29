@StudentDirectory
Feature: Find an enrolled student in the student directory

Scenario: An administrator finds an enrolled child in the student directory
    Given a school in "Pakistan" registered by its administrator
    And the school administrator adds a class offering for the academic year "2026-27" with the currency "PKR" and 2 seats
    When the school administrator opens the admission enquiries page
    And the school administrator records a phone enquiry for the child "Ali Khan" with the parent "Sara Khan" and the phone "+923001234567"
    And the school administrator approves and enrols the child "Ali Khan" in the first class with a free seat
    And the school administrator opens the students directory
    Then the students directory lists the student "Ali Khan"
    When the school administrator opens the student "Ali Khan" from the directory
    Then the page of the student "Ali Khan" survives a reload and leads back to the list
