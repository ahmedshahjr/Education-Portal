# Board columns and labels

The automation moves tickets through these board columns and labels, and this page says what each one means.

| Column | Meaning |
|---|---|
| AI Grooming | Grooming agent reads the ticket; a person hands tickets here. |
| AI Grooming Done | Grooming left questions; waiting for a person's answers. |
| AI Development In Progress | Developer agent builds, reviews and merges. |
| AI Development Done | Not a stop for the automation. A merged ticket goes straight to QA; people may still use this column. |
| QA Environment Manual AI/Testing | Merged into development. The ticket comment says whether it is on staging yet; a person tests it there. |

Labels:

- `ai-pipeline`: added when a queen run picks a ticket up. Outside AI Grooming, the automation touches only tickets with this label.
- `ai-running`: a queen run has claimed the ticket. It is removed when that run's work on the ticket ends.
