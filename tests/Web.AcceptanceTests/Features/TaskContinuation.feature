@TaskContinuation
Feature: Task continuation
    Authenticated users return to the step they left, without AI and without losing their history

Scenario: User returns to the step they left on another day
    Given a user is working on the first step of a task
    When the user finishes the step and leaves the next one for later
    Then the next step is offered first
    When the user signs in again in a new browser
    And another task is added
    Then the next step is offered first
    When the user starts the offered step
    Then the session shows the next step and the history keeps the first one

Scenario: An unfinished step stays with its owner
    Given a user is working on the first step of a task
    When the user leaves the session to continue later
    Then the unfinished step is ready to start again
    When a different user signs in in the same browser
    Then no earlier work is shown

Scenario: An old tab does not overwrite a newer step
    Given a user is working on the first step of a task
    When the user finishes the step and saves the next one in a second tab
    Then the first tab keeps its text and shows the step that was saved
