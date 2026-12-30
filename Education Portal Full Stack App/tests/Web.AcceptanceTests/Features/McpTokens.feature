@McpTokens
Feature: Access tokens for AI tools

Scenario: A school administrator switches access on, creates a token, sees it once and revokes it
    Given the portal owner has switched AI tool access on for the portal
    And a school in "Pakistan" registered by its administrator
    When the school administrator opens the access token screen
    And the school administrator switches AI tool access for the school on
    And the school administrator creates an access token named "Claude desktop"
    Then the new token is shown once
    And the token "Claude desktop" is listed as "Active"
    When the school administrator revokes the token "Claude desktop"
    Then the token "Claude desktop" is listed as "Revoked"
    When the school administrator switches AI tool access for the school off
    Then the screen says AI tool access is off
