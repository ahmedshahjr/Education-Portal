@StudentAdmission
Feature: Admit a student with an identity document

Scenario: A school in Pakistan can choose the CNIC when it admits a student
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the student admission form
    Then the identity document choices include "CNIC (Pakistan)"

Scenario: A CNIC in the wrong format is refused before the form is sent
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the student admission form
    And the school administrator chooses the identity document "CNIC (Pakistan)" with the number "12345"
    Then the identity number shows the format error
    And the student cannot be admitted while the number is wrong

Scenario: A school in the UAE is offered the Emirates ID and not the Pakistani CNIC
    Given a school in "United Arab Emirates" registered by its administrator
    When the school administrator opens the student admission form
    Then the identity document choices include "Emirates ID (UAE)"
    And the identity document choices do not include "CNIC (Pakistan)"
