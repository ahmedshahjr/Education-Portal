@Vehicles
Feature: Keep the vehicles of a campus

Scenario: A school administrator adds a vehicle on its page, changes it and deletes it
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the transport page
    And the school administrator adds the vehicle "LEA-1234" with 30 seats
    Then the vehicles list shows "LEA-1234" with "0 / 30" seats
    When the school administrator changes the seats of "LEA-1234" to 40
    Then the vehicles list shows "LEA-1234" with "0 / 40" seats
    When the school administrator deletes the vehicle "LEA-1234"
    Then the vehicles list no longer shows "LEA-1234"

Scenario: Leaving the vehicle page with typed changes asks first
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the transport page
    And the school administrator types the plate "LEA-9" for a new vehicle and cancels
    Then the page asks before the changes are lost
