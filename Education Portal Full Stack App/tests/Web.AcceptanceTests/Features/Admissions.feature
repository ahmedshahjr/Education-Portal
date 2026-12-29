@Admissions
Feature: Record and find an admission enquiry

Scenario: A front desk officer records a phone enquiry and finds it in the list
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the admission enquiries page
    And the school administrator records a phone enquiry for the child "Ali Khan" with the parent "Sara Khan" and the phone "+923001234567"
    Then the admission enquiries list shows the child "Ali Khan"
    When the school administrator opens the enquiry of the child "Ali Khan"
    Then the enquiry has its own page for the child "Ali Khan"

Scenario: A phone number with letters is refused before the enquiry is recorded
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the admission enquiries page
    And the school administrator records a phone enquiry for the child "Ali Khan" with the parent "Sara Khan" and the phone "12ab"
    Then the admission enquiry form shows the phone format error
    And the admission enquiries list does not show the child "Ali Khan"

Scenario: An administrator approves an enquiry and enrols the child in a class with a free seat
    Given a school in "Pakistan" registered by its administrator
    And the school administrator adds a class offering for the academic year "2026-27" with the currency "PKR" and 2 seats
    When the school administrator opens the admission enquiries page
    And the school administrator records a phone enquiry for the child "Ali Khan" with the parent "Sara Khan" and the phone "+923001234567"
    And the school administrator approves and enrols the child "Ali Khan" in the first class with a free seat
    Then the admission enquiries list shows the status "Enrolled"
