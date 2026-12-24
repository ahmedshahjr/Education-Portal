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

Scenario: HR requests a salary change and saves the bank account on the compensation tab
    Given a school in "United Arab Emirates" with a teacher and HR and Payroll enabled
    When the school administrator signs in on the school's domain
    And the school administrator opens the "/staff/onboard" page
    And the school administrator onboards "Omar Compensation" as a teaching staff member with 20 weekly periods
    When the school administrator opens the "/staff" page
    And the school administrator opens the profile of "Omar Compensation"
    And the school administrator requests a monthly salary of 85000 on the compensation tab
    Then the salary changes list shows 85000 as pending
    When the school administrator saves the bank account "GB82 WEST 1234 5698 7654 32"
    Then the bank account shows it ends in "5432"

Scenario: The profile shows the clearance and the exit of the staff member on its tabs
    Given a school in "United Arab Emirates" with a teacher and HR and Payroll enabled
    When the school administrator signs in on the school's domain
    And the school administrator opens the "/staff/onboard" page
    And the school administrator onboards "Tara Teacher" as a teaching staff member with 24 weekly periods
    And the school administrator opens the "/staff-clearances" page
    And the school administrator records a clearance for "Tara Teacher"
    And the school administrator opens the "/exit-clearances" page
    And the school administrator starts the exit of "Tara Teacher" with the reason "Resigned to join another school"
    And the school administrator opens the "/staff" page
    And the school administrator opens the profile of "Tara Teacher"
    And the school administrator opens the "Compliance and clearances" tab
    Then the clearances tab shows a clearance with standing "Pending"
    When the school administrator opens the "Exit clearance" tab
    Then the exit tab shows the status "In progress"
