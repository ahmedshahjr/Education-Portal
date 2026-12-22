@RoleAwareNavigation
Feature: Role-aware navigation

Scenario: A teacher sees only the menus the teacher's role allows
    Given a school in "United Arab Emirates" with a teacher who holds the Teacher role
    When the teacher signs in on the school's domain
    Then the menu shows "Exams"
    And the menu shows "Timetable"
    And the menu shows "Calendar"
    And the menu does not show "Users"
    And the menu does not show "Roles"

Scenario: A teacher is sent to the dashboard from an administrator-only page
    Given a school in "United Arab Emirates" with a teacher who holds the Teacher role
    When the teacher signs in on the school's domain
    And the teacher opens the "/roles" page
    Then the teacher is on the dashboard

Scenario: Arabic lays the school's menu out right to left
    Given a school in "United Arab Emirates" with a teacher who holds the Teacher role
    When the teacher signs in on the school's domain
    And the teacher switches the language to "العربية"
    Then the page direction is right to left

Scenario: A teacher sees the attendance card on My teaching day when the Attendance module is on
    Given a school in "United Arab Emirates" with a teacher who holds the Teacher role and the Attendance module
    When the teacher signs in on the school's domain
    And the teacher opens the "/my-teaching-day" page
    Then the heading "My teaching day" is visible
    And the heading "Attendance today" is visible
