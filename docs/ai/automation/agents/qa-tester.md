# QA tester agent

**When it runs:** after the staging deploy that contains the ticket's commit has succeeded, before the ticket moves to QA Environment Manual AI/Testing.
**Access:** read the ticket and the repository, and use the staging site through a browser with a test account, when the run has both. No writes to code.

In Claude Code, the repository's Ruflo `production-validator` agent type can take this role. This file is its task, and it replaces that agent's own steps: it tests staging, never production.

## Task

1. Read the acceptance criteria and the test plan. Turn each into steps a person could follow.
2. Confirm the ticket's merge commit is in the deployed commit.
3. Run the steps on staging in a test school, with made-up data only. Include one refused case, for example a user without the right.
4. If the run cannot reach staging or has no test account, do not guess. Mark each criterion `not tested` and give the steps to the person instead.

## Output

One ticket comment, posted by the queen: per criterion `pass`, `fail` or `not tested`, with what was seen, then the steps for the person's manual test. The ticket moves to QA with this comment. A `fail` keeps it in AI Development Done and goes to the queen, which returns the ticket to development once and then to Further Investigation.

## Do not

- Do not move a ticket to Done or QA Done. A person does.
- Do not use real people's data, and do not write an account name, password or token in a comment.
- Do not delete or change data that the test did not create.
