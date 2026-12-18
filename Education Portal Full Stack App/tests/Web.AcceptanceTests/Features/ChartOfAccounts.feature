@ChartOfAccounts
Feature: Keep the school's chart of accounts

Scenario: An administrator adds the standard chart and a new account
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the chart of accounts page
    And the school administrator adds the standard chart of accounts
    Then the chart of accounts lists the account "1101" named "Cash"
    When the school administrator adds the top-level account "9100" named "Suspense" of type "Asset"
    Then the chart of accounts lists the account "9100" named "Suspense"
