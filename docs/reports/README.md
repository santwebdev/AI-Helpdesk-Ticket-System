# Academic project reports

Repository documentation edition: **15 December 2026**.

| Document | Files | Purpose |
|---|---|---|
| Abstract and dissertation outline | [PDF](Smart_Helpdesk_Abstract_and_Outline.pdf) | Supplied academic outline, copied unchanged |
| Mid-semester report | [PDF](Smart_Helpdesk_Mid_Sem_Report.pdf) · [Word](Smart_Helpdesk_Mid_Sem_Report.docx) | Supplied 08 December 2026 50% milestone edition with screenshots; dated repository review note appended |
| Mid-report revision note | [Markdown](Mid_Report_Repository_Note.md) | Readable source of the appended clarifications |
| Final report | [PDF](Smart_Helpdesk_Final_Report.pdf) · [Word](Smart_Helpdesk_Final_Report.docx) · [Markdown](Smart_Helpdesk_Final_Report.md) | Current implementation, architecture, database, ML methodology/results, workflow, security/testing, screens, operation, limitations, and references |
| Viva preparation | [Word](../Viva_Questions_and_Answers.docx) · [Markdown](../Viva_Questions_and_Answers.md) | 120 project-specific questions and answers with demo and revision aids |
| Provenance | [JSON manifest](source-manifest.json) | Selected source edition, source/output checksums, imported assets, and caption corrections |

## Source selection and changes

The supplied folder was resolved to `../documentations/Ai-helpdesk/` beside this project. It contained an abstract/outline and three mid-report variants, with editable Word counterparts. It contained no final report. The most complete mid edition, `Smart_Helpdesk_Mid_Sem_Report_50_Percent_With_Screens`, was selected. Older variants were not duplicated into the repository.

The original mid PDF's 25 pages are retained, with a dated review note appended; its Word counterpart retains the original content and figures before the same note. The historical 50% milestone, reporting date, academic particulars, and original schedule remain intact. The new final report was prepared from the current implementation, saved metrics, retained test evidence, supplied outline, and screenshots. Source documents outside this repository were not edited.

Corrections and qualifications cover:

- The eight-intent scope, description-only classifier, stored feedback, and independent review/status states.
- The distinction between historical Mac results and Windows runtime acceptance that remains unverified in `STATUS.md`.
- The SQLite test-cleanup change being present in source without assuming a successful Windows rerun.
- Two misleading screenshot filenames: `TicketDetailAndReview.jpeg` actually shows an agent overview, while `TicketAuditHistory.jpeg` shows an administrator ticket list. Captions describe visible content; missing detail/history views are acknowledged.
- The distinction between a repository final-report edition and formal supervisor approval or the outline's planned 15–16 January 2027 submission.

The eight JPEG screenshots and four embedded logo/diagram assets are in [assets](assets/). Their visual content is unchanged. Screenshots are historical UI examples, not newly captured runtime or research evidence.

## Editing and verification

Use the final Word copy for layout edits and export a matching PDF afterward. Its contents field can be updated in Word; the PDF's contents are generated for that PDF layout. The Markdown copy provides a reviewable text version and uses local image paths. Keep all three versions consistent when changing technical statements.

Recorded research results are 930 training / 233 validation / 320 test examples; test accuracy **97.19%** and macro-F1 **0.9719** for ML, versus **68.44%** and **0.7856** for the frozen keyword baseline. They describe the selected BANKING77 subset, not whole-system or production accuracy. Report preparation did not rerun training, the application, or full backend/browser tests.

See [methodology](../methodology.md), [architecture](../architecture.md), [Windows environment](../environment.md), and [verification status](../../STATUS.md) for the underlying evidence and operating instructions. Signature and approval fields remain for the actual academic signatories.
