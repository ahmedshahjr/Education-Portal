@HomeroomSections
Feature: Homeroom sections

Scenario: An administrator names the homeroom teacher of a section
    Given a school in "United Arab Emirates" with a class and a teacher
    When the administrator signs in on the school's domain
    And the administrator opens the "/homerooms" page
    And the administrator names the teacher as the homeroom teacher of section "A"
    Then the message "Homeroom teacher assigned." is visible
