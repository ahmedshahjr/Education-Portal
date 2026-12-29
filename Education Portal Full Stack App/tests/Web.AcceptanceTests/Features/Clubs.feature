@Clubs
Feature: Add a club and see it on the clubs screen

Scenario: A school administrator adds a club to the main campus and sees it listed
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the clubs page
    And the school administrator adds the club "Robotics" with the description "Meets on Thursdays"
    Then the clubs list shows the club "Robotics" on the main campus with 0 members
    When the school administrator opens the club "Robotics"
    Then the page of the club "Robotics" survives a reload and leads back to the list

Scenario: A club with a blank name is refused before anything is sent
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the clubs page
    And the school administrator tries to add a club with the name "   "
    Then the clubs form does not send the club
