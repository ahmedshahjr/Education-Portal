@StaffClearances
Feature: Record a staff clearance and verify it

Scenario: The school administrator records a clearance and verifies it with an expiry date
    Given a school in "United Arab Emirates" with a teacher and HR and Payroll enabled
    When the school administrator signs in on the school's domain
    And the school administrator opens the "/staff-clearances" page
    And the school administrator records a clearance for "Tara Teacher"
    Then the clearance list shows "Tara Teacher" as "Pending"
    When the school administrator verifies the clearance of "Tara Teacher" until "2027-12-31"
    Then the clearance list shows "Tara Teacher" as "Verified"
