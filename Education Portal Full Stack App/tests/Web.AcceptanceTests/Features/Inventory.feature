@Inventory
Feature: Register school assets and check them for duplicates

Scenario: A school administrator registers an asset and finds it in the register
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the inventory page
    And the school administrator registers the asset with the serial number "LAP-001" named "Laptop" in the category "IT"
    Then the asset register shows the serial number "LAP-001"
    When the school administrator opens the asset with the serial number "LAP-001"
    Then the asset has its own page named "Laptop"

Scenario: A second asset with the same serial number on the same campus is refused
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the inventory page
    And the school administrator registers the asset with the serial number "LAP-001" named "Laptop" in the category "IT"
    And the school administrator registers the asset with the serial number "LAP-001" named "Projector" in the category "AV"
    Then the inventory page shows the error "Another asset on this campus already has this serial number."
