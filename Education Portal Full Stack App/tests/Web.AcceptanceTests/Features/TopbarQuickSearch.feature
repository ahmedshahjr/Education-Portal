@TopbarQuickSearch
Feature: Topbar quick-jump search and shortcuts

Scenario: A teacher finds a screen with the quick search and opens it from the keyboard
    Given a school in "United Arab Emirates" with a teacher for quick search
    When the quick-search teacher signs in on the school's domain
    And the quick-search teacher opens the quick search
    And the quick-search teacher types "exams"
    And the quick-search teacher presses "Enter"
    Then the quick-search teacher is on the "/exams" page

Scenario: The quick search does not offer a screen the teacher's role hides
    Given a school in "United Arab Emirates" with a teacher for quick search
    When the quick-search teacher signs in on the school's domain
    And the quick-search teacher opens the quick search
    And the quick-search teacher types "roles"
    Then the quick search says no screens match

Scenario: The shortcuts button lists the screens the teacher may open
    Given a school in "United Arab Emirates" with a teacher for quick search
    When the quick-search teacher signs in on the school's domain
    Then the quick shortcuts button is visible
    When the quick-search teacher opens the quick shortcuts
    Then the quick shortcuts list shows "Dashboard"
    And the quick shortcuts list does not show "Users"

Scenario: The teacher changes the password voluntarily and goes back to the portal
    Given a school in "United Arab Emirates" with a teacher for quick search
    When the quick-search teacher signs in on the school's domain
    And the quick-search teacher opens the account menu
    And the quick-search teacher chooses "Change password"
    Then the quick-search teacher is on the "/change-password" page
    When the quick-search teacher chooses "Back"
    Then the quick-search teacher is on the "/" page
