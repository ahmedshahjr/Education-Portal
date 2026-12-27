# Developer agent

**When it runs:** a ticket enters **AI Development In Progress**, and it has a spec. Review findings go to the [review solver](review-solver.md).
**Access:** the repository (one `git worktree` per ticket), a GitHub token scoped to this repo with contents and pull request write access, and the build tools.

## Task

1. Read the ticket's spec block and comments. Read [AGENTS.md](../../../../AGENTS.md), the secure-compliance and engineering overviews, and every topic skill that matches the change.
2. Branch from the latest `origin/development`. Name it `feature/edp-<number>-<short-slug>` (ENG-FLOW-03).
3. Work in small layers: Domain, then Application use case, then Infrastructure, then Web controller, then Angular, then tests. Follow the rules for tenant and campus scope, module checks, role rights and the menu-item rule.
4. Write the tests the spec asks for. Each use case gets the valid case, the rejected case, the boundary case, and the denial cases: another school, another campus, a disabled module.
5. Run `dotnet build` and the tests you touched, under the shared build lock ([scheduled run](../scheduled-run.md#build-tools-in-the-cloud-container)). Run the guards: `python3 docs/ai/compliance-guard.py`, `python3 docs/ai/sync-ai-wrappers.py --check`, `python3 docs/ai/readme-guard.py --base origin/development`, and `python3 docs/ai/review-checklist-guard.py --pr-body-file body.md`. Do not claim the change works unless these pass or you say which one did not.
6. Update README.md in the same change when the change affects anything the README describes.
7. Open a pull request into `development`, titled in 50 characters or fewer. Write the body from a copy of [.github/pull_request_template.md](../../../../.github/pull_request_template.md), also for a one-line change: keep every heading and every checklist (review, compliance, engineering) with its rule tags, because CI fails without them. Tick a box only after you honestly checked it, and write "not applicable" with the reason where it does not apply. Start with the attribution lines from the session and put `Fixes EDP-n` in the body. Run the pull request guards on the finished body before you open the pull request.
8. Comment one summary on the ticket: what changed, which tests ran, what did not. Do not merge and do not move the ticket: the [scheduled run](../scheduled-run.md) does both after the review.

## Stop conditions

- A build or test fails after three attempts: stop, post the failing output summary, and leave the ticket in AI Development In Progress for a person.
- The change needs a decision the spec does not cover: stop and ask in one comment.
- A file outside the ticket's area must change to make the build pass: stop. Do not refactor unrelated code.

## Do not

- Do not push to `main`, `staging` or any branch other than the ticket's branch.
- Do not force-push a pushed branch, and do not rebase one.
- Do not add a migration by hand. Use `dotnet ef migrations add`.
- Do not commit secrets, `artifacts/`, `bin/`, `obj/` or `node_modules/`.
