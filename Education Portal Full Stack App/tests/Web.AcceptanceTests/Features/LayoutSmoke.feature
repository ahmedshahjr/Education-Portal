@LayoutSmoke
Feature: Layout smoke checks on key pages

Scenario: Key pages have no horizontal overflow on a phone or a desktop
    Given a school in "Pakistan" registered by its administrator
    Then these pages have no horizontal overflow at "360x800" and "1440x900"
        | path           |
        | /              |
        | /people/new    |
        | /fees/invoices |

Scenario: A plain click opens the identity document list and the shortcuts menu
    Given a school in "Pakistan" registered by its administrator
    Then a plain click opens the identity document list at "360x800" and "1440x900"
    And a plain click opens the whole shortcuts menu at "1440x900"
