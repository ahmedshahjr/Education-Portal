@StudentImport
Feature: Import students from an Excel file

Scenario: An administrator checks and imports a valid student file
    Given a school in "Pakistan" registered by its administrator
    And the school administrator adds a class offering for the academic year "2026-27" with the currency "PKR" and 30 seats
    When the school administrator opens the student import page
    And the school administrator chooses the campus "Main campus" and the file "students-import-valid.xlsx"
    And the school administrator checks the import file
    Then the import check says "1 of 1 rows are valid."
    When the school administrator imports the checked file
    Then the import says "Imported 1 students."
    When the school administrator opens the import history
    Then the import history lists an import with the outcome "Imported"

Scenario: A file with a wrong date is shown row by row and cannot be imported
    Given a school in "Pakistan" registered by its administrator
    And the school administrator adds a class offering for the academic year "2026-27" with the currency "PKR" and 30 seats
    When the school administrator opens the student import page
    And the school administrator chooses the campus "Main campus" and the file "students-import-wrong-date.xlsx"
    And the school administrator checks the import file
    Then the import check shows the error "Use the date format yyyy-MM-dd."
    And the import all button is disabled
