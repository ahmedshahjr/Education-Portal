@Library
Feature: Add library titles and check them out

Scenario: A school administrator adds a book to the library catalogue
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the library page
    And the school administrator adds the book "Dune" by "Frank Herbert" in the category "Fiction" with the copy barcodes "DUNE-001"
    Then the library catalogue lists the title "Dune"

Scenario: A school administrator sees the circulation rules and saves a new loan period
    Given a school in "Pakistan" registered by its administrator
    When the school administrator opens the library page
    And the school administrator saves the loan period of 7 days
    Then the library page shows the message "The library rules are saved."
