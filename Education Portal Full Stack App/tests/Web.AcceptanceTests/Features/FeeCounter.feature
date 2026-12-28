@FeeCounter
Feature: Take a counter payment against a student invoice

Scenario: A payment at the counter is recorded and a receipt is issued
    Given a school with an open fee invoice of 1000
    When the school administrator opens the fee counter for its campus
    And the school administrator takes a payment of 400 received today
    Then the counter shows that a receipt was issued

Scenario: An amount above the invoice balance is refused at the counter
    Given a school with an open fee invoice of 1000
    When the school administrator opens the fee counter for its campus
    And the school administrator enters the payment amount 1500
    Then the counter shows that the amount is more than the balance
