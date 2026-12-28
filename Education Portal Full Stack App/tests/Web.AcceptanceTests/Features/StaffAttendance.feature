@StaffAttendance
Feature: Record a staff member's attendance mark in the register

Scenario: The school administrator records a late mark and sees it in the register
    Given a school in "United Arab Emirates" with a teacher and HR and Payroll enabled
    When the school administrator signs in on the school's domain
    And the school administrator opens the "/staff-attendance" page
    And the school administrator records the mark "Late" for "Tara Teacher" with the remarks "Bus delay"
    Then the register shows "Tara Teacher" as "Late" with "Bus delay"
