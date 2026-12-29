@FeeConcessions
Feature: Approve and revoke a student fee concession with segregation of duties

Scenario: The proposer cannot approve, and a principal approves and revokes
    Given a school with a pending concession proposed by its administrator
    When the school administrator approves the concession with a reason
    Then the concessions screen refuses the approval
    When the principal approves the concession with a reason
    Then the concessions screen says the concession is approved
    When the principal revokes the concession with a reason
    Then the concessions screen says the concession is revoked
