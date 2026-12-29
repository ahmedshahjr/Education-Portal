@DashboardCharts
Feature: Dashboard charts

Scenario: A school administrator sees the school's charts
    Given a school with a campus for the dashboard charts
    When the chart administrator signs in on the school's domain
    Then the chart "Students per campus" is visible
    And the chart "Staff per campus" is visible
    And the chart "New enrolments per month" is visible

Scenario: The master administrator sees the charts of all schools
    Given a school with a campus for the dashboard charts
    When the master administrator signs in to see the charts
    Then the chart "Schools by status" is visible
    And the chart "Schools by subscription" is visible

Scenario: A school administrator sees the charts laid out right to left in Arabic
    Given a school with a campus for the dashboard charts
    And the visitor has chosen Arabic
    When the chart administrator signs in on the school's domain
    Then the page is laid out right to left
    And the chart "الطلاب لكل حرم" is visible
