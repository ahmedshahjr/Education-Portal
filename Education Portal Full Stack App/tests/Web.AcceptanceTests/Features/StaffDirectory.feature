@StaffDirectory
Feature: Onboard a staff member and open their profile

Scenario: The staff directory is empty until someone is onboarded
    Given a school in "United Arab Emirates" with a teacher and HR and Payroll enabled
    When the school administrator signs in on the school's domain
    And the school administrator opens the "/staff" page
    Then the staff directory shows the empty state "No staff yet"

Scenario: A teacher is onboarded and appears in the directory with a profile
    Given a school in "United Arab Emirates" with a teacher and HR and Payroll enabled
    When the school administrator signs in on the school's domain
    And the school administrator opens the "/staff/onboard" page
    And the school administrator onboards "Tara Teacher" as a teaching staff member with 24 weekly periods
    Then the staff profile shows the maximum weekly periods 24
    When the school administrator opens the "/staff" page
    Then the staff directory lists "Tara Teacher" with the track "Teaching"
    When the school administrator opens the profile of "Tara Teacher"
    Then the staff profile shows the maximum weekly periods 24
