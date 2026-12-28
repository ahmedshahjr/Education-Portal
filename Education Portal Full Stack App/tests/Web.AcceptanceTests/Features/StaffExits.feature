@ExitClearance
Feature: Start a staff exit and clear its departments

Scenario: The school administrator starts an exit and the automatic departments clear
    Given a school in "United Arab Emirates" with a teacher and HR and Payroll enabled
    When the school administrator signs in on the school's domain
    And the school administrator opens the "/exit-clearances" page
    And the school administrator starts the exit of "Tara Teacher" with the reason "Resigned to join another school"
    Then the exit of "Tara Teacher" shows 2 departments cleared
    And the exit of "Tara Teacher" is in progress

Scenario: The exit completes once the Loans department is signed off
    Given a school in "United Arab Emirates" with a teacher and HR and Payroll enabled
    When the school administrator signs in on the school's domain
    And the school administrator opens the "/exit-clearances" page
    And the school administrator starts the exit of "Tara Teacher" with the reason "Resigned to join another school"
    And the school administrator signs off the Loans department of "Tara Teacher"
    And the school administrator completes the exit of "Tara Teacher"
    Then the exit of "Tara Teacher" is completed
