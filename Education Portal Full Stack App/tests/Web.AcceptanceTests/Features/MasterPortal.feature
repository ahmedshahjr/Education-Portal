@MasterPortal
Feature: Master portal

Scenario: The master administrator reviews the plans and price books
    Given a signed-in master administrator
    When the user opens the "/pricing" page
    Then the master page shows the heading "Plans and prices"
    And the master page shows the heading "Plans"
    And the master page shows the heading "Price books"

Scenario: The master administrator reviews the module catalogue
    Given a signed-in master administrator
    When the user opens the "/modules" page
    Then the master page shows the heading "Modules"

Scenario: The master administrator reviews the country packs
    Given a signed-in master administrator
    When the user opens the "/country-packs" page
    Then the master page shows the heading "Country packs"

Scenario: A visitor who is not signed in is sent to sign in before a master page
    Given a logged out user
    When the user opens the "/pricing" page
    Then the sign-in form is shown

Scenario: The master administrator filters the countries from the column header
    Given a signed-in master administrator
    When the user opens the "/countries" page
    Then the list shows "Pakistan"
    And the list shows "Saudi Arabia"
    When the user ticks "English, Urdu" in the filter of the "Languages" column
    Then the list shows "Pakistan"
    And the list does not show "Saudi Arabia"
    When the user clears the column filters
    Then the list shows "Saudi Arabia"
