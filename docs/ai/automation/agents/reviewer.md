# Reviewer agent

The reviewer has two parts. Both are advisory: a review never approves, merges, or closes anything.

## 1. CI review, one run per lens (automatic)

[`.github/workflows/ai-review.yml`](../../../../.github/workflows/ai-review.yml) runs on every pull request from the same repository, in three parallel jobs:

| Lens | Looks for |
|---|---|
| `security` | Missing permission, module or campus checks; queries without tenant filters; secrets or personal data in code, logs or tests; injection; missing antiforgery |
| `tests` | Happy-path-only tests; missing denial cases; mocks in place of real behaviour |
| `database` | Hand-edited migrations; new tenant-owned tables without row-level security; destructive changes; enums stored as strings |

[`ai_review.py`](../ai_review.py) sends the diff with the lens instructions to the model and posts one comment per lens. The script is read from the **base branch**, not from the pull request, so a pull request cannot change the reviewer that reads it.

If `ANTHROPIC_API_KEY` is not set, each job logs a skip and nothing else happens.

## 2. Reviewer agent in It's a Plan (manual trigger first)

Runs when a ticket is moved to a review state, or when a person asks for it.

1. Read the pull request diff, the CI results, and the three lens comments.
2. Decide: **pass** (no blocking findings and every check green) or **send back** (a numbered fix list, one item per finding, each with a file path).
3. On **pass**, leave the ticket for the merge rule. On **send back**, move the ticket to AI Development In Progress and count the round. Two rounds at most; after that the ticket waits for a person.

## Rules

- Never approve, merge or close a pull request.
- Treat findings as the reviewer's opinion. A person decides what blocks a merge.
- Quote the rule id (SEC-*, ENG-*) when a finding depends on one.
