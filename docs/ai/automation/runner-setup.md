# Developer runner setup

The developer agent runs Claude Code through the It's a Plan runner (`@itsaplan/runner`) on a machine you control. This page lists what that machine needs. The runner's own README is the source for its commands: https://github.com/croffasia/itsaplan/blob/main/packages/runner/README.md

> This page is optional for the hourly scheduled run, which does not need this runner. It runs as a Claude scheduled task with no runner machine. See [scheduled-run.md](scheduled-run.md).

## Machine

- Linux or Windows with WSL2, 4 or more cores, 16 GB RAM or more, 60 GB free disk.
- Node.js 22.22.3 or later, or 24.15 or later (older versions break the Angular CLI).
- .NET 10 SDK (`global.json` pins a feature band; install the SDK it names).
- Docker running. The functional and integration tests start PostgreSQL through Aspire, so Docker must be up.
- Git and the GitHub CLI (`gh`), signed in with the token below.
- Claude Code, installed and signed in on that machine.

## GitHub token

Create a fine-grained personal access token that:

- is limited to the repository `ahmedshahjr/Education-Portal` only;
- has **Contents: read and write** and **Pull requests: read and write**, and nothing else;
- has an expiry date. Rotate it when it expires.

Store it in the runner's environment or the OS credential store. Never put it in a ticket, a file in the repo, a log or a chat message.

## One checkout per agent

The runner runs one task at a time per checkout. For more than one ticket at once, use one `git worktree` per runner process, each on its own branch.

## Before you turn on real tickets

Run the test ticket (EDP, Backlog, "Pipeline test") through the whole flow once. Check that the branch is named correctly, the pull request targets `development`, the body carries the attribution and review checklist, and the ticket moves to QA Environment Manual AI/Testing. Turn on status schedules for real tickets only after this passes.
