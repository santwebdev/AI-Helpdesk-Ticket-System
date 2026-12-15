# Design and Development of an AI-Based Smart Helpdesk and Ticket Management System with Automated Classification and Human Feedback

Final Dissertation / Project Report

S1-26_CSIWZG628T: Dissertation

Shinde Priti Haridas — BITS ID: 2022WB86652

WILP – M.Tech | Eighth Semester | Academic Year 2026–2027

Dissertation work carried out at Wipro – Pune

Under the supervision of Kaustubh Pawar, Wipro Technologies, Pune

Birla Institute of Technology & Science, Pilani

Work Integrated Learning Programmes (WILP) Division

Repository edition prepared on 15 December 2026

## Dissertation particulars

| Particular | Details |
| --- | --- |
| Student | Shinde Priti Haridas |
| BITS ID | 2022WB86652 |
| Student email | 2022WB86652@wilp.bits-pilani.ac.in |
| Degree programme | WILP – M.Tech |
| Course | S1-26_CSIWZG628T: Dissertation |
| Organisation | Wipro – Pune |
| Supervisor | Kaustubh Pawar; B.E.; Project Engineering; Wipro Technologies, Pune |
| Additional examiner | Jamuna Balmiki; B.E.; PMO Lead; Wipro Technologies, Mysuru |
| Research area | Artificial intelligence, natural language processing, and automated ticket management |
| Report preparation date | 15 December 2026 |
| Original planned final submission | 15–16 January 2027, as recorded in the supplied outline |
| Technical reporting basis | Current repository, saved experimental/verification artifacts, supplied mid report and screenshots |

Candidate and academic particulars are retained from the supplied dissertation abstract/outline and mid-semester report. This repository edition documents implemented behavior and available evidence; it does not establish formal academic acceptance or change the approved submission schedule.

Student signature: ____________________    Date: ____________________

Supervisor signature: __________________    Date: ____________________

Additional examiner signature: __________    Date: ____________________

Supervisor/examiner remarks: __________________________________________________

## Abstract

This project develops an AI-based helpdesk that connects automatic intent classification to a traceable support workflow. Customers describe a banking-support issue in natural language. A locally saved ML.NET classifier predicts one of eight supported intents, and database configuration routes the ticket to a support team. Agents claim team tickets, communicate with customers, review categories, and advance a controlled lifecycle. Administrators manage teams, memberships, routing mappings, and classification review. Original predictions are retained separately from reviewed categories so that model decisions and human corrections remain inspectable.

The implementation uses Angular and Angular Material for the interface, ASP.NET Core for JSON APIs and business rules, ASP.NET Core Identity for cookie authentication, and Entity Framework Core with SQLite for persistence. The classifier applies ML.NET text featurisation and multiclass SDCA Maximum Entropy to ticket descriptions only. Training is offline; the API loads a saved pipeline with matching metadata and checksum. Human feedback is stored for future curated offline retraining and does not automatically update the running model. When inference is unavailable, tickets still save for manual classification.

The experiment uses an audited eight-category BANKING77 subset with 930 training, 233 validation, and 320 reserved test examples. The recorded model achieves 97.19% test accuracy and approximately 0.9719 macro-F1; the frozen keyword comparator achieves 68.44% and approximately 0.7856. The absolute accuracy difference is 28.75 percentage points on this selected dataset. Recorded warm prediction timing excludes HTTP, persistence, and rendering.

These results and earlier passing application checks were produced on the historical macOS Arm64 development environment. The current installation scripts target Windows 11 x64, while successful Windows runtime verification is not established by the repository status. The work demonstrates an integrated academic prototype rather than general banking-support accuracy or production readiness. Important limitations are restricted intent coverage, no verified unknown-intent rejection, uncalibrated prediction scores, and the need for continued human review.

Keywords: Helpdesk; intent classification; ML.NET; SDCA; BANKING77; human review; Angular; ASP.NET Core; SQLite.

## Document contents

1. Introduction and objectives
2. Background and related work
3. Requirements, scope, and technology selection
4. System architecture and component design
5. Database design and consistency
6. Dataset and machine-learning methodology
7. Application implementation and complete workflow
8. Experimental results and analysis
9. Security, testing, and verification evidence
10. Application screens and evidence interpretation
11. Installation, operation, and troubleshooting
12. Work-plan reconciliation and deliverables
13. Limitations and future development
14. Conclusion
Appendix A. API reference
Appendix B. Source-code and evidence map
References

PDF contents page numbers are generated from the rendered report. Word headings support document navigation; update the contents field in Word after layout changes.

# 1. Introduction and objectives

## 1.1 Problem statement

A support request needs both an initial interpretation and an accountable handling process. Similar issues may be expressed with different wording, while similar words can describe different intents. For example, a card payment that is pending differs from a declined payment, and a card that has not arrived requires a different response from a card that has stopped working. Manual categorisation creates a routing task before useful support can begin.

Classification alone does not complete that task. A practical system must record ownership, determine which staff can see a request, avoid competing claims, preserve conversations, control status changes, and make corrections visible. The project therefore combines a learned category predictor with deterministic business rules and persistent review history.

## 1.2 Objectives

- Implement customer, agent, and administrator access with server-enforced permissions.
- Provide ticket creation, filtered lists, team queues, exclusive claims, comments, and status tracking.
- Prepare a reproducible eight-intent BANKING77 dataset with explicit leakage controls.
- Train and integrate a real saved ML.NET text classifier rather than substitute keyword rules at runtime.
- Route categories through configurable teams and support human acceptance or correction.
- Preserve original predictions, model identity, reviewed outcomes, and audit events.
- Compare the classifier with a frozen keyword baseline using held-out metrics and measured inference latency.

## 1.3 Research question and contribution

The research question is whether a trained description-based classifier improves on a transparent fixed keyword baseline for the selected eight banking intents. The engineering contribution is the integration of that classifier with a permission-controlled helpdesk and a traceable human-review process. No new optimisation algorithm, universal model superiority, or real-bank deployment outcome is claimed.

## 1.4 Reporting boundary

The supplied mid-semester report is dated 08 December 2026 and presents an indicative 50% milestone. This final-report repository edition describes the implemented source and recorded evidence available on 15 December 2026. It is not a new runtime experiment, supervisor sign-off, or proof that every item in the original acceptance schedule has been completed. In particular, Windows regression and deployment/load validation remain evidence gaps.

# 2. Background and related work

## 2.1 Banking intent classification

Casanueva et al. introduce BANKING77 alongside research on resource-efficient intent detection using pretrained dual sentence encoders [1]. The released dataset contains 13,083 annotated examples across 77 intents. This project uses eight selected categories from that dataset and a different classifier; it does not reproduce the paper's encoder experiments or claim a directly comparable benchmark result.

The selected source files are pinned to a specific PolyAI repository revision [2]. Restricting the experiment makes the demonstration tractable, but it also narrows the conclusions. Performance on this subset cannot establish accuracy for all BANKING77 intents, novel customer requests, or another organisation's helpdesk.

## 2.2 Rule-based and learned classification

An explicit keyword comparator is easy to inspect and provides a useful project reference point. However, its outcomes depend on manually chosen fragments and rule order. The trained approach learns distinctions from labelled descriptions after numeric text transformation. The comparison in this report applies only to the implemented frozen rules and the selected model; alternatives such as transformers, SVMs, or other linear models were not evaluated here.

## 2.3 Model serving and persistence guidance

Microsoft's ML.NET guidance explains loading a saved pipeline for prediction and notes that PredictionEngine is not thread-safe [3]. The API therefore locks its shared engine. Pooling is an appropriate future design option, but the repository does not currently use a prediction-engine pool.

EF Core documentation describes optimistic concurrency through an original-value comparison on a configured concurrency token, including application-managed tokens for SQLite [4]. The project uses this pattern for ticket updates. These references motivate specific implementation choices; actual application behavior is established by the source files and tests listed later.

# 3. Requirements, scope, and technology selection

## 3.1 Actors and access scope

| Actor | Main responsibilities | Visibility |
| --- | --- | --- |
| Customer | Create tickets, read progress, comment, request category review | Own tickets |
| Agent | Inspect team queue, claim, review categories, comment, advance status | Current team tickets; handling requires assignment |
| Administrator | Handle all tickets; manage teams, routing, memberships, review queue | All tickets and configuration |

## 3.2 Functional requirements

The implemented scope includes authenticated ticket submission, unique ticket numbers, description classification, configurable routing, agent claims, conversations, independent classification review, forward-only status changes, history, dashboards, filtering, pagination, and authorised CSV export. The administrator configures existing supported category mappings and team memberships; the interface does not teach new intents by creating a team.

Offline requirements include source verification, audited splits, full training, smoke training, model serialization, separate-process prediction, and validation/reserved-test reporting. User-created or manually labelled demonstration tickets are application records and are excluded from the research dataset.

## 3.3 Quality requirements and tradeoffs

Permissions must hold even when a client bypasses the interface. Ticket reception should survive classifier failure. Original predictions must remain available after correction. Data/model versions should be identifiable, and competing updates should fail rather than silently overwrite an intervening change. These requirements are implemented through service-level visibility, nullable classification references, metadata hashes, history records, and a concurrency token.

The application is intentionally local and bounded. SQLite avoids database-server setup, while serialised inference keeps shared-engine use simple. These choices support a college demonstration but require reassessment under concurrent production load.

## 3.4 Technical specification

| Component | Repository configuration |
| --- | --- |
| API language/framework | C#; ASP.NET Core; target framework net10.0 |
| Local SDK | .NET SDK 10.0.404 |
| Identity and persistence | ASP.NET Core Identity / EF Core SQLite packages 10.0.15 |
| Frontend | Angular 21.2.26; Material/CDK 21.2.14 |
| Frontend tools | CLI/build 21.2.30; TypeScript 5.9.3; RxJS 7.8.2 |
| Machine learning | ML.NET 5.0.1; SdcaMaximumEntropy |
| CSV handling | Python standard library for preparation; CsvHelper 33.1.0 for training |
| Tests | xUnit integration tests; Playwright 1.56.1 browser workflows |
| Setup target | Windows 11 x64; 64-bit PowerShell 5.1 or PowerShell 7 |
| Prerequisites | Node.js 24.x x64; Python 3.12 x64; optional Google Chrome for browser tests |
| Local origins | UI 127.0.0.1:4200; API 127.0.0.1:5080 |

These are pinned or documented project versions, not claims about current upstream releases. No Docker, paid AI API, cloud account, or GPU is required. Initial installation and dataset acquisition require internet; normal inference uses local files.

# 4. System architecture and component design

![Figure 1. Functional architecture, retained from the supplied mid-semester report.](assets/architecture.png)

## 4.1 Online request path

Angular sends relative /api requests through its development proxy. ASP.NET Core controllers receive validated request records and delegate ticket operations to TicketService. The service obtains the current actor, applies resource permissions, optionally requests classification, and persists changes through HelpdeskDbContext. The model is an in-process dependency; there is no Python prediction server or external language-model API.

## 4.2 Offline model path

prepare_data.py creates audited CSV splits and provenance. SmartHelpdesk.Trainer fits the shared pipeline, writes model.zip and metadata.json, and produces validation/test reports. The API loads the saved model lazily and retains its engine. Reviewed application data is a possible future curated training input, not an implemented online learning connection.

## 4.3 Solution responsibilities

| Component | Responsibility |
| --- | --- |
| SmartHelpdesk.Api | Controllers, authentication, service rules, entities, SQLite, reporting |
| SmartHelpdesk.ML | TicketInput, TicketPrediction, supported classes, pipeline definition |
| SmartHelpdesk.Trainer | CSV parsing, train/save/reload, baseline comparison, evaluation artifacts |
| SmartHelpdesk.Tests | HTTP integration tests with Identity/antiforgery and isolated SQLite |
| smart-helpdesk-ui | Standalone Angular components, routing, forms, HTTP access, presentation |
| scripts | Windows setup, local SDK selection, training, verification, launch |

## 4.4 Service lifetimes and failure handling

HelpdeskDbContext and TicketService are scoped to requests. ITicketClassifier is a singleton whose lock serializes model initialization and prediction. Before loading, the classifier computes the model SHA256 and compares it with sibling metadata. Failed loading, malformed metadata, inference exceptions, or unusable output produce a manual-review path rather than block ticket creation.

Program.cs translates known service errors into HTTP problem responses, converts EF concurrency failures to 409, and logs unexpected exceptions before returning a generic 500. GET /api/health is a simple liveness response; it does not test database availability, model readiness, or complete workflow health.

# 5. Database design and consistency

![Figure 2. Conceptual persistent entities, retained from the supplied mid-semester report.](assets/database.png)

The figure is a conceptual relationship overview. Exact field names and constraints are defined in Entities.cs, HelpdeskDbContext.cs, and the committed migration; for example, category routing uses AssignedTeamId.

## 5.1 Entity responsibilities

| Entity | Main fields and purpose |
| --- | --- |
| AppUser | Identity user plus optional TeamId; roles use Identity relationships |
| Team | Unique team name identifying a support queue |
| Category | Unique code, display name, configured AssignedTeamId |
| Ticket | Owner, title, description, original/current categories, team/agent, status, review state, model metadata, UTC times, Version |
| TicketComment | Ticket, author, message, UTC creation time |
| TicketHistory | Ticket, actor, event type, old/new values, UTC creation time |

A ticket belongs to a customer and may reference an assigned agent and classification reviewer. It has many comments and history events. Category/team/agent/reviewer fields are nullable where the workflow permits an unclassified, unclaimed, or unreviewed state. Identity additionally manages roles, user-role links, claims, logins, and tokens.

## 5.2 Original prediction versus operational category

PredictedCategoryId stores the original mapped prediction, while CurrentCategoryId stores the category used after any review. ModelVersion and PredictionScore preserve prediction context. Reviewer identity and time describe the later human decision. This separation prevents a correction from erasing the evidence required to inspect disagreement.

## 5.3 Constraints, indexes, and transactions

Unique indexes cover ticket numbers, category codes, and team names. Other indexes cover customer/time, team/status, review state, and comment/history ticket-time access. Foreign keys protect relationships. DTOs and service checks validate lengths and meaningful content; SQLite's type/length behavior should not be mistaken for equivalent application validation.

Workflow mutations and their history are accumulated before a single SaveChangesAsync call, using EF Core's relational transaction behavior. Application times are stored in UTC and displayed in local browser time. Committed migrations establish the schema; development startup applies them before optional demo seeding, while production would apply them through a controlled deployment step.

## 5.4 Optimistic concurrency

Ticket.Version is a GUID marked as a concurrency token. On a tracked ticket update, SaveChangesAsync generates a new value and EF compares the original value when saving. A competing change after the request's read produces a concurrency failure and HTTP 409. This protects overlapping server read-modify-write operations; it is not a client-supplied ETag protocol for detecting every stale browser view.

# 6. Dataset and machine-learning methodology

## 6.1 Data source and selected categories

The source is PolyAI BANKING77 at revision 57ec275d8078af65b7731c2a98be812d844a6d6b [2], attributed to Casanueva et al. [1] and distributed under the recorded CC BY 4.0 license. Only the following categories enter this experiment. Initial team assignments are application configuration and can change independently of trained category labels.

| Intent | Initial team | Train | Validation | Test |
| --- | --- | --- | --- | --- |
| card_arrival | Cards Support | 122 | 31 | 40 |
| card_not_working | Cards Support | 89 | 22 | 40 |
| pending_card_payment | Payments Support | 127 | 32 | 40 |
| declined_card_payment | Payments Support | 122 | 31 | 40 |
| pending_transfer | Transfers Support | 118 | 30 | 40 |
| cancel_transfer | Transfers Support | 126 | 31 | 40 |
| cash_withdrawal_charge | ATM Support | 142 | 35 | 40 |
| passcode_forgotten | Account Support | 84 | 21 | 40 |
| Total |  | 930 | 233 | 320 |

## 6.2 Auditing and splitting

The original source sizes are 10,003 train and 3,080 test messages. Filtering the selected labels yields 1,164 training-source and 320 test-source messages. One selected training duplicate is removed, leaving 1,163 messages for the training/validation split. The recorded selected subset has no blank messages, label conflicts, or cross-source overlaps.

Auditing uses casefolded text with collapsed whitespace while retaining original text for model input. All conflicting-label messages would be dropped. Within each source the first duplicate is retained; across sources the test copy takes precedence and any corresponding train copy is removed. A final assertion rejects normalized-message overlap among resulting splits.

Within each class, sorting by SHA256 of 42: plus normalized text determines the split. The first rounded 20% forms validation, with the remainder used for fitting. The original filtered test source remains reserved. Final counts are 930 training, 233 validation, and 320 test messages; each test category has 40 examples.

## 6.3 Model pipeline

The shared ModelPipeline applies MapValueToKey to Label, FeaturizeText with library defaults to Description, multiclass SdcaMaximumEntropy training, and MapKeyToValue for the predicted label. Settings are seed 42, one training thread, and at most 100 iterations. The experiment does not implement a custom tokenizer or claim a separately tuned TF-IDF configuration.

Only descriptions are model input. Titles, identities, teams, statuses, and corrections are excluded. The fitted preprocessing and classifier are serialized together. A 96-example smoke model, comprising 12 real examples per class, checks feasibility, and another process reloads a saved pipeline for prediction. The full saved model uses only the 930 training rows; it is not refitted on validation data.

## 6.4 Comparator and experimental freeze

KeywordBaseline.cs implements ordered phrase/fragment checks for the eight intents and returns unclassified if no rule matches. Both methods receive the same description input. Rules are an independent experimental comparator, never an API fallback. Initial model/rules were compared on validation without a tuning search, and fixed choices were recorded in docs/experiment-freeze.json before final test evaluation.

The final test results are now known. Future selection must not repeatedly reuse that test source as unseen evidence. Reproduction of unchanged choices is valid as reproduction, while algorithm or category changes require a documented new experiment and evaluation design.

## 6.5 Metrics and measurement procedure

For each class, precision = TP/(TP+FP), recall = TP/(TP+FN), and F1 = 2PR/(P+R), using zero for undefined denominators. Macro-F1 is the unweighted mean of the eight F1 scores. Accuracy is the total correct count divided by all evaluated examples, including baseline abstentions. Confusion-matrix rows are true labels and columns predictions, including unclassified.

Timing uses an already loaded pipeline and created engine, 30 warmup calls, and one sequential pass over the same test messages with Stopwatch around each call. It excludes model load, engine creation, HTTP, database access, browser rendering, and concurrent throughput. No forced garbage collection is used. Very short baseline calls approach timer resolution, so exact speedup ratios are not reliable.

## 6.6 Reproducibility artifacts

The manifest records source revision/hashes, audit policy, split policy, category counts, and prepared-file hashes. Model metadata records configuration, timestamp, model SHA256, and a banking8- hash-based version. Reports retain per-class metrics, matrices, environment, timings, and hashed per-example predictions. Generated dataset messages and model binaries are excluded from new source additions; retained artifacts support inspection without treating application fixtures as research observations.

# 7. Application implementation and complete workflow

![Figure 3. Main processing paths, retained from the supplied mid-semester report.](assets/workflow.png)

The figure illustrates the normal review path. Classification review and operational status are independent in the implementation: the service does not require a completed review before a permitted status transition. Unclassified tickets require administrator categorisation before an ordinary team agent can see and claim them.

## 7.1 Authentication and initial state

The client requests an antiforgery token before login, posts credentials, obtains current-user information, and refreshes the token after the identity change. Identity issues an HttpOnly authentication cookie. The Angular Api service stores current-user state in a signal and wraps HttpClient with Promise-based async methods. Route guards choose suitable screens; all meaningful permissions are repeated on the API.

## 7.2 Ticket creation and initial routing

Only customers create tickets. CreateTicketRequest limits title length to 3–160 characters and description to 10–6000, with additional trimmed-content checks. The service predicts from the trimmed description, finds a supported category by code, and reads its configured team. The ticket starts Open with NeedsReview=true, an HD- identifier derived from a GUID, and creation/classification history.

When the model cannot produce a mapped category, the record still saves with nullable category/team fields and remains in the administrator review scope. A missing or corrupt model is an availability failure; unrelated text receiving a plausible known class is a different failure that this classifier cannot reliably detect.

## 7.3 Listing, visibility, and claims

Customers see their own rows, agents their current team's rows, and administrators all rows. Detail and mutation lookup reuse this scope. Lists apply filters and title/number search after visibility, then stable descending order, Skip/Take, and a maximum page size of 100. An invisible ticket returns 404.

An agent may claim an unassigned, non-closed ticket belonging to the current team. A claim records AssignedAgentId and history; duplicate claims return conflict. Ordinary agent comments, review, and status actions require that assignment. Administrators can handle tickets directly and do not use the agent-only claim operation.

## 7.4 Comments and status transitions

Comments retain author and UTC creation time. Owners can participate in their own non-closed conversation, eligible assigned agents can respond, and administrators can comment on visible non-closed tickets. Closed conversations are read-only.

Status advances exactly Open → InProgress → Resolved → Closed. The service rejects skips, backward movement, and reopening. Status events and timestamps are persisted with history. The frontend reveals the next permitted step, while the server independently checks the transition.

## 7.5 Human review and repeat review

An assigned eligible agent or administrator accepts the current category or selects a correction. The service updates the current category and configured team, clears an incompatible assignment, records reviewer/time and history, and clears NeedsReview. The original prediction remains unchanged.

A customer may request category review again, including after closure. This enables NeedsReview and clears current reviewer/time, with a history entry. It does not reopen status or the conversation. Stored feedback can support later curation, but neither review nor export changes model weights.

## 7.6 Administrative consistency

Changing a category mapping reroutes matching existing tickets and releases incompatible assignments. Moving an agent to a different team releases assignments outside that team. Team membership is loaded from the database during actor construction, so visibility follows current membership rather than an outdated team value in a cookie.

## 7.7 Dashboard and export

Reports use the same visible-ticket query. Active totals include Open/InProgress; resolved totals include Resolved/Closed. Status/category charts and recent-ticket lists describe application workload, not model accuracy. Eight seeded manual fixtures carry IsDemo=true, while browser workflows can add separately named real application records.

CSV export includes original/current category, review state, model version/score, and fixture status. It quotes cells, doubles quotes, and prefixes formula-like values before spreadsheet use. Loading all visible rows into memory is suitable for this demonstration but is a future scaling concern.

## 7.8 Frontend implementation

Standalone Angular components implement login, overview, ticket list/create/detail, and settings. Template-driven forms use ngModel; Material provides controls, and SCSS implements responsive layouts and simple charts. The application explicitly uses zone.js with zone-based change detection and event coalescing. Loading, empty, error, and success states support understandable interaction. Cross-user updates require refresh/reload rather than SignalR or another live push mechanism.

# 8. Experimental results and analysis

## 8.1 Recorded validation and reserved-test outcomes

| Method | Validation accuracy | Validation macro-F1 | Test accuracy | Test macro-F1 |
| --- | --- | --- | --- | --- |
| ML.NET text + SDCA | 93.56% | 0.9317 | 97.19% | 0.9719 |
| Frozen keyword rules | 65.67% | 0.7611 | 68.44% | 0.7856 |

These are the saved historical measurements, not newly rerun results. The experiment is restricted to the selected eight-intent dataset. Model accuracy counts 311 correct predictions from 320 examples, versus 219 for the baseline: an absolute difference of 28.75 percentage points. The baseline abstains on 92 test examples, all counted as incorrect in accuracy. Macro-F1 differs from accuracy because it averages class-specific precision/recall balances.

## 8.2 Per-category model performance

| Intent | Support | Precision | Recall | F1 |
| --- | --- | --- | --- | --- |
| card_arrival | 40 | 0.9512 | 0.9750 | 0.9630 |
| card_not_working | 40 | 0.9500 | 0.9500 | 0.9500 |
| pending_card_payment | 40 | 0.9487 | 0.9250 | 0.9367 |
| declined_card_payment | 40 | 0.9512 | 0.9750 | 0.9630 |
| pending_transfer | 40 | 1.0000 | 0.9750 | 0.9873 |
| cancel_transfer | 40 | 1.0000 | 0.9750 | 0.9873 |
| cash_withdrawal_charge | 40 | 0.9756 | 1.0000 | 0.9877 |
| passcode_forgotten | 40 | 1.0000 | 1.0000 | 1.0000 |

The lowest recorded test F1 is for pending_card_payment, with 37 of 40 messages correctly classified. passcode_forgotten reaches 40/40 on this small sample. Neither result establishes population-level certainty; confidence intervals and external-domain evaluation are not included.

## 8.3 Confusion matrix

| True / predicted | CA | CN | PC | DC | PT | CT | WC | PF | U |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| CA | 39 | 1 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| CN | 1 | 38 | 0 | 1 | 0 | 0 | 0 | 0 | 0 |
| PC | 0 | 1 | 37 | 1 | 0 | 0 | 1 | 0 | 0 |
| DC | 1 | 0 | 0 | 39 | 0 | 0 | 0 | 0 | 0 |
| PT | 0 | 0 | 1 | 0 | 39 | 0 | 0 | 0 | 0 |
| CT | 0 | 0 | 1 | 0 | 0 | 39 | 0 | 0 | 0 |
| WC | 0 | 0 | 0 | 0 | 0 | 0 | 40 | 0 | 0 |
| PF | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 40 | 0 |

Rows are true categories; columns are predictions. Abbreviations: CA card_arrival; CN card_not_working; PC pending_card_payment; DC declined_card_payment; PT pending_transfer; CT cancel_transfer; WC cash_withdrawal_charge; PF passcode_forgotten; U unclassified. Diagonal counts sum to 311. The extra unclassified column is retained for consistency with baseline reports; the ML model does not abstain in this recorded test.

## 8.4 Timing and interpretation

| Method | Mean ms | Median ms | p95 ms |
| --- | --- | --- | --- |
| ML.NET text + SDCA | 0.046939 | 0.0379 | 0.1044 |
| Keyword rules | 0.000237 | 0.0002 | 0.0005 |

The environment recorded in the test report is native Arm64 macOS 26.7.1 with .NET runtime 10.0.15. These measurements describe warm single-engine calls. They cannot establish Windows timing, end-to-end response time, or throughput under concurrent ticket creation. The baseline is computationally simpler but less accurate in this experiment.

## 8.5 Threats to validity

The test subset is small, balanced, and confined to eight selected intents from one public dataset. No real-bank deployment study, multilingual analysis, confidence interval, or broad model comparison is reported. Selection was frozen before the reserved test, but that test is now observed. Human correction effectiveness and retraining improvements are future research questions; the current scores do not measure either.

# 9. Security, testing, and verification evidence

## 9.1 Request and resource protection

Identity manages password hashing, unique email, and lockout; configuration requires a 12-character minimum and five failed attempts trigger five minutes of lockout. Login has an IP-based fixed-window limit of 30 requests per minute. The auth cookie uses HttpOnly and SameSite Strict, with secure cookies required outside development/testing and a four-hour sliding expiration span.

Antiforgery validation applies to unsafe controller requests, including login. The readable XSRF-TOKEN request-token cookie is distinct from the HttpOnly authentication cookie; Angular copies its token into X-XSRF-TOKEN for relative /api calls. The development proxy avoids browser cross-origin API requests. EF LINQ queries and normal Angular text interpolation reduce SQL/HTML injection exposure, while validation and CSV escaping address their respective input/output boundaries.

These controls do not establish a comprehensive security audit. Identity role checks are supplemented by ownership, current team, and assignment checks. Production operation needs target-specific security, privacy, provisioning, and HTTPS validation.

## 9.2 Verification matrix

| Check | Available evidence | Qualification |
| --- | --- | --- |
| Backend build and integration cases | STATUS.md; artifacts/verification/backend-tests.trx | Historical Mac build and 12 passing cases |
| Browser workflows | workflow.spec.ts; browser-tests.json; STATUS.md | Historical three Chrome scenarios |
| ML serialization and reload | Trainer commands; metadata; recorded status | Real saved pipeline; separate-process reload recorded |
| Dataset reproducibility | Manifest and recorded repeated preparation | Deterministic counts and prepared-file hashes |
| Held-out quality | Validation/test JSON and prediction CSVs | Eight-class dataset results only |
| Migration consistency and seed repetition | Committed migration and historical status | No pending changes recorded; idempotent fixtures |
| Windows setup scripts | PowerShell scripts; static verification record | Syntax/static checks are not a full Windows runtime pass |
| Windows application/browser execution | Workflow definition exists | Successful target-platform run is not established in current STATUS.md |
| Production hosting and concurrency | No completed deployment/load evidence | Remains future validation |

## 9.3 Backend and browser coverage

Integration tests use WebApplicationFactory, actual Identity cookies and antiforgery, and isolated SQLite databases. They exercise ownership, team/claim rules, correction/rerouting, status sequencing, history, review requests, missing or unknown classification, configuration effects, export visibility, and CSV formula/quote handling. Most workflow tests use a controlled classifier stub; the actual missing-model case retains the saved-model implementation. Model quality is measured separately by the trainer, not inferred from stubbed API tests.

Playwright covers customer creation through agent review/resolution and customer visibility, admin configuration/mobile rendering, and failed login/empty queue/logout/session renewal. The supplied status records three earlier passing scenarios. Screenshots are supporting interface evidence and cannot prove unseen permission, database, or learning behavior.

## 9.4 Evidence reconciliation

The supplied mid report mentions a Windows SQLite cleanup attempt and a pool-clearing correction. Current test source does clear the relevant pool before fixture-directory deletion. However, retained repository evidence does not establish a subsequent successful Windows run. This report therefore retains Windows validation as pending rather than treating that narrative or the existence of a CI file as a pass.

Preparation of this report checked documentation, source, saved metrics, artifact consistency, and report files. It did not rerun training, the application, or full backend/browser suites. Existing results remain attributed to their original environment.

# 10. Application screens and evidence interpretation

## 10.1 Screenshot provenance

The following images are the user's supplied screenshots, copied without changing their visual content. They are historical application views, not newly captured executions. Captions describe the actual visible screen rather than rely on filenames. In particular, TicketDetailAndReview.jpeg shows an agent overview, and TicketAuditHistory.jpeg shows an administrator all-ticket list. No supplied image actually proves a detail/review panel or an audit-history panel.

Workload counters and ticket text reflect the screenshot capture state. They are not evaluation examples or certified real customer records. Visible out-of-scope ticket subjects with known-class predictions illustrate why eight-intent classification must remain subject to review.

## 10.2 Login and customer overview

![Figure 4. Login screen with local demonstration role shortcuts.](assets/LoginAndRoleBasedEntry.jpeg)

![Figure 5. Customer overview with workload counters and create/export actions.](assets/DashboardOverview.jpeg)

## 10.3 Customer ticket creation and listing

![Figure 6. Customer ticket-creation form with title and description inputs.](assets/CustomerTicketCreation.jpeg)

![Figure 7. Customer ticket list with search, filters, status, and review indicators.](assets/CustomerTicketList.jpeg)

## 10.4 Agent workspace

![Figure 8. Agent overview; supplied filename TicketDetailAndReview.jpeg.](assets/TicketDetailAndReview.jpeg)

![Figure 9. Agent team queue showing review/status values and labelled demonstration records.](assets/AgentTeamQueue.jpeg)

## 10.5 Administrator workspace

![Figure 10. Administrator configuration for category-to-team mappings.](assets/AdminConfiguration.jpeg)

![Figure 11. Administrator all-ticket list; supplied filename TicketAuditHistory.jpeg.](assets/TicketAuditHistory.jpeg)

Actual detail/review and history screenshots can be added after a fresh application run. Their implementation is described from source and covered by recorded workflow tests; this report does not fabricate replacement screenshots.

# 11. Installation, operation, and troubleshooting

## 11.1 Documented Windows installation

Use Windows 11 x64 with 64-bit PowerShell 5.1 or PowerShell 7. Install Node.js 24.x x64 and Python 3.12 x64 on PATH. Google Chrome is optional for the documented browser tests. From the repository root:

```powershell
Set-ExecutionPolicy -Scope Process -ExecutionPolicy RemoteSigned
.\scripts\setup.ps1
.\scripts\start.ps1
```

The execution-policy setting applies to that terminal. setup.ps1 downloads the pinned Windows x64 SDK, verifies Microsoft's SHA512, restores locked packages, prepares data, performs smoke/full training and evaluation, builds, applies migrations, runs backend checks, and builds Angular. Start opens both services; visit http://127.0.0.1:4200 and use Ctrl+C to stop them. This is a documented procedure whose successful target execution still needs retained evidence.

## 11.2 Accounts, paths, and model lifecycle

Development seeding requires ASPNETCORE_ENVIRONMENT=Development and SeedDemo=true. Example accounts are customer@demo.local, cards@demo.local, and admin@demo.local, using the public development-only password DemoHelpdesk!2026. No self-registration or password-reset email screen is implemented. Fixtures are idempotent and existing mappings/memberships are preserved on restart.

The default database is src/SmartHelpdesk.Api/App_Data/helpdesk.db. Paths resolve relative to the API content root, with Paths__Database and Paths__Model environment overrides available. A trusted replacement model needs matching sibling metadata. Run train.ps1 and restart the API after retraining. Runtime databases, downloaded datasets, and model archives are not evidence substitutes for committed provenance/reports.

## 11.3 Verification commands

```powershell
# Run from repository root
.\scripts\verify.ps1
.\scripts\train.ps1

# Restart API after training; keep app running for browser tests
Set-Location src/smart-helpdesk-ui
npm.cmd run e2e
```

Use the local dotnet.ps1 wrapper for manual .NET commands. If Chrome is unavailable, install Playwright Chromium and adjust the configured browser channel as documented in README.md. Do not transfer generated SDKs, node_modules, or bin/obj between operating systems; restore and rebuild on the target machine.

## 11.4 Common operational issues

| Symptom | Diagnostic action |
| --- | --- |
| Scripts cannot execute | Check process-scoped policy and downloaded ZIP blocking; follow organisation policy |
| Node/Python not found | Confirm x64 installation, PATH, reopened terminal, and Python Store alias |
| Package/data download failure | Inspect proxy/network and pinned-file hashes; use documented manual dataset input |
| Login fails or no accounts | Check development environment, SeedDemo, hostname consistency, CSRF refresh, and lockout |
| API unreachable | Confirm both services, ports 4200/5080, and /api proxy target |
| Ticket saves without category | Inspect model path, ZIP/metadata hash, API logs, and supported category mapping |
| Competing ticket update | Refresh after HTTP 409 and inspect current ownership/status |
| Browser test cannot launch | Check Chrome installation or configured Chromium alternative |

## 11.5 Deployment boundary

Angular's production build produces dist/smart-helpdesk-ui/browser. A future deployment should serve the frontend and proxy /api from the same origin, use HTTPS and provisioned accounts, and apply migrations explicitly. Production publishing, high concurrency, and recovery procedures have not been validated by the existing local-demo evidence.

# 12. Work-plan reconciliation and deliverables

## 12.1 Original plan versus present evidence

| Original work package | Original planned dates | Repository-edition assessment |
| --- | --- | --- |
| Requirements/literature | 30 Oct–10 Nov 2026 | Scope, role requirements, outline and references documented |
| System design | 11–20 Nov 2026 | Architecture, schema, permissions, and workflow documented |
| Frontend development | 21 Nov–05 Dec 2026 | Role screens implemented; supplied screenshots and historical browser evidence |
| Backend/database | 06–20 Dec 2026 | API/services/migration implemented; recorded Mac integration results; Windows confirmation pending |
| AI integration | 21 Dec 2026–05 Jan 2027 | Saved-model path and early fixed experiment already available; target revalidation pending |
| Testing/validation | 06–12 Jan 2027 | Historical tests available; planned target acceptance remains separate |
| Evaluation/optimisation | 13–14 Jan 2027 | Stored fixed experiment documented; no new optimisation claims |
| Final submission | 15–16 Jan 2027 | Repository final-report edition prepared 15 Dec; formal submission/sign-off remains distinct |

The schedule is retained from the supplied outline. Source and experiments being available earlier than a planned phase is not proof of formal acceptance. The historical mid report's 50% value is a planning estimate rather than a present source-code measurement or certified completion percentage.

## 12.2 Deliverables present

The repository contains the API, UI, shared ML pipeline, trainer, tests, committed migration, Windows setup scripts, dependency locks, data/model provenance, saved research reports, verification records, architecture/methodology/demo documentation, and a 120-question viva guide. This report package adds the supplied abstract/outline, a repository-noted mid report, this final report in editable and PDF formats, and screenshot/figure assets with provenance.

## 12.3 Remaining acceptance actions

Record a successful Windows setup/verify/browser run; capture genuine ticket detail/review/history screens; review the scope and limitations with the supervisor; and complete signatures and submission steps through the academic process. Production hosting/load evaluation and feedback retraining require separate future work and should not be implied by academic report preparation.

# 13. Limitations and future development

## 13.1 Model and experimental limitations

The classifier is restricted to eight English-language banking intents. It has no verified unknown-intent detector, multilabel handling, or calibrated correctness probabilities. Unrelated requests, language changes, misspellings, novel intents, and distribution shift can produce confident wrong classes. Every new ticket is therefore marked for human review, and users can request review again.

The reserved test set contains only 40 messages per class, with no uncertainty estimates, independent deployment study, or comparison across a wide family of models. The title is excluded by design. Future category expansion, richer inputs, or model selection requires suitable labelled data and a fresh evaluation design rather than tuning against the already observed test set.

## 13.2 Workflow and operational limitations

Human review does not automatically learn from corrections, and the status service does not enforce review completion before progression. The audit trail is stored application history rather than an immutable external ledger. Model hash checking identifies file consistency but does not authenticate an untrusted source.

SQLite, serialized inference, and in-memory dashboard/export processing favor a bounded local demonstration. No email delivery, SLA escalation, real-time push, banking transactions, cloud integration, self-service registration/reset screens, or production banking certification is present. Successful Windows and published HTTPS execution still need evidence.

## 13.3 Prioritised future work

| Direction | Proposed work | Evidence required |
| --- | --- | --- |
| Target acceptance | Execute Windows setup, backend and browser checks; capture missing views | Platform-tagged logs and test artifacts |
| Unknown-intent handling | Design rejection/detection with representative unsupported queries | Separate in/out-of-domain quality measures |
| Feedback learning | Curate consented corrections; deduplicate; train a versioned candidate offline | Fresh evaluation, reviewer checks, rollback comparison |
| Scale | Server database, prediction pool, aggregate queries, streamed export | Concurrency, latency, failure-recovery tests |
| Product extension | More intents/languages, account provisioning, notifications, SLA features | Feature-specific data and acceptance criteria |

These are proposals rather than implemented capabilities. They should preserve current ownership, routing, history, and review semantics as the system grows.

# 14. Conclusion

The project integrates local intent classification with a complete, traceable helpdesk prototype. Angular presents role-oriented screens; ASP.NET Core enforces identity and resource permissions; EF Core/SQLite persist requests and audit events; and ML.NET supplies saved-pipeline classification. Configurable routing and human corrections connect predictions to operational handling while retaining original model decisions.

The recorded eight-category experiment supports the chosen classifier over the implemented frozen keyword baseline: 311 versus 219 correct predictions on 320 reserved examples, with test macro-F1 approximately 0.9719 versus 0.7856. These conclusions remain limited to that dataset and historical environment. Current Windows runtime acceptance, broader-domain quality, automatic feedback retraining, and production deployment are not established. The repository provides an inspectable academic implementation and a clear basis for the next validation steps.

# Appendix A. API reference

Unsafe controller actions require the authentication/antiforgery conditions described earlier. Resource permissions remain enforced in addition to the roles shown.

| Method and path | Purpose / permission |
| --- | --- |
| GET /api/auth/csrf | Obtain request token; anonymous allowed |
| POST /api/auth/login | Identity cookie sign-in; login rate limit and CSRF |
| POST /api/auth/logout | Authenticated sign-out |
| GET /api/auth/me | Current identity, roles, team |
| GET /api/tickets | Visibility-scoped filters and pagination |
| POST /api/tickets | Customer creates title/description ticket |
| GET /api/tickets/{id} | Visible ticket detail |
| POST /api/tickets/{id}/claim | Agent claims eligible unassigned team ticket |
| POST /api/tickets/{id}/comments | Owner/eligible handler/admin comments; closed blocked |
| PATCH /api/tickets/{id}/status | Eligible agent/admin advances one status |
| POST /api/tickets/{id}/category-review | Eligible agent/admin accepts or corrects category |
| POST /api/tickets/{id}/request-review | Owner requests category review |
| GET /api/catalog | Authenticated teams and supported categories |
| GET /api/admin/agents | Administrator lists agents |
| POST /api/admin/teams | Administrator creates team |
| PUT /api/admin/agents/{id}/team | Administrator changes membership |
| PUT /api/admin/categories/{id}/team | Administrator changes routing |
| GET /api/reports/dashboard | Visibility-scoped workload summaries |
| GET /api/reports/export | Visibility-scoped CSV download |
| GET /api/health | Simple public liveness response |

Success responses include 200, 201 for creation, and 204 for empty action responses. Expected failures include 400 validation, 401 authentication, 403 forbidden action, 404 missing/invisible resource, 409 invalid transition/detected concurrency, and 429 login rate limiting.

# Appendix B. Source-code and evidence map

| Repository path | Evidence or responsibility |
| --- | --- |
| src/SmartHelpdesk.Api/Program.cs | DI, middleware, Identity/CSRF/rate configuration, SQLite, development startup |
| src/SmartHelpdesk.Api/Services/TicketService.cs | Ownership/team visibility, creation, claims, status, review, history |
| src/SmartHelpdesk.Api/Services/Classifier.cs | Lazy saved pipeline, checksum, engine locking, failure handling |
| src/SmartHelpdesk.Api/Data/ | Entities, constraints, concurrency, development fixtures |
| src/SmartHelpdesk.Api/Controllers/ | Endpoints, request DTOs, staff detail projection, configuration and export |
| src/SmartHelpdesk.ML/Contracts.cs | Classes, input/output schema, model pipeline |
| src/SmartHelpdesk.Trainer/ | Training, comparator rules, evaluation calculations |
| scripts/prepare_data.py | Pinned sources, audit policy, deterministic split |
| src/smart-helpdesk-ui/src/app/ | API service, screens, guards, forms, role presentation |
| tests/SmartHelpdesk.Tests/HelpdeskTests.cs | Integration fixture, classifier stub, workflow/security assertions |
| src/smart-helpdesk-ui/e2e/workflow.spec.ts | Three browser scenarios |
| artifacts/reports/ | Counts, metrics, matrices, timings, hashed predictions |
| artifacts/models/metadata.json | Saved model version/hash and provenance |
| docs/experiment-freeze.json | Frozen model/comparator choices |
| artifacts/verification/; STATUS.md | Historical checks and verification boundary |
| docs/reports/source-manifest.json | Imported-report and image provenance/checksums |
| docs/Viva_Questions_and_Answers.docx | Project-specific viva preparation |

# References

[1] Casanueva, I., Temčinas, T., Gerz, D., Henderson, M., and Vulić, I. (2020). Efficient Intent Detection with Dual Sentence Encoders. Proceedings of the 2nd Workshop on Natural Language Processing for Conversational AI, pp. 38–45. https://aclanthology.org/2020.nlp4convai-1.5/

[2] PolyAI. BANKING77, task-specific-datasets, pinned revision 57ec275d8078af65b7731c2a98be812d844a6d6b. Dataset attribution/license recorded by the project. https://github.com/PolyAI-LDN/task-specific-datasets/tree/57ec275d8078af65b7731c2a98be812d844a6d6b/banking_data

[3] Microsoft Learn. Make predictions with a trained model — ML.NET. Saved pipelines and PredictionEngine thread-safety guidance. https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/machine-learning-model-predictions-ml-net

[4] Microsoft Learn. Handling Concurrency Conflicts — Entity Framework Core. https://learn.microsoft.com/en-us/ef/core/saving/concurrency

[5] Project source and retained evidence: README.md; STATUS.md; docs/architecture.md; docs/methodology.md; docs/environment.md; source, test, metadata, freeze, and report files identified in Appendix B. Reviewed 15 December 2026.

[6] Supplied academic material: Smart_Helpdesk_Abstract_and_Outline.pdf; Smart_Helpdesk_Mid_Sem_Report_50_Percent_With_Screens.pdf; its editable Word counterpart; and the eight JPEG files in the supplied Screens directory. Original files retained unchanged outside the repository; provenance is recorded in source-manifest.json.
