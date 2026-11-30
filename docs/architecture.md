# Architecture and database

One API application owns authentication, validation, permissions, routing, persistence and reports. ML contracts are shared with an offline trainer. Angular only displays actions available to the signed-in user; the server independently checks every operation.

```mermaid
flowchart LR
  C[Customer / Agent / Admin] --> UI[Angular 21 + Material :4200]
  UI -->|same-origin /api proxy; Identity cookie + CSRF header| API[ASP.NET Core 10 controllers :5080]
  API --> S[TicketService: ownership, team, claim, workflow]
  S --> DB[(EF Core SQLite + Identity)]
  S --> ML[SavedModelClassifier: serialized PredictionEngine]
  ML --> ZIP[model.zip + metadata.json]
  DATA[BANKING77 pinned CSV] --> PREP[Python CSV audit + deterministic splits]
  PREP --> TRAIN[Offline ML.NET Trainer]
  TRAIN --> ZIP
  TRAIN --> REPORTS[Validation + reserved test reports]
  DB -->|reviewed corrections; manual curation| FUTURE[Future offline training data]
```

The API loads the saved pipeline, never the rule baseline. A singleton lock covers model initialization and inference because ML.NET `PredictionEngine` is not thread-safe. This is simple and bounded for a local demonstration; requests serialize during inference. A higher-throughput system could replace it with `PredictionEnginePool`. Model SHA256 must match its sibling metadata. Missing files, bad metadata, inference errors, and unknown category codes save tickets requiring manual review. Models reload at API restart. [ML.NET prediction guidance](https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/machine-learning-model-predictions-ml-net).

```mermaid
erDiagram
  AspNetUsers }o--o| Teams : membership
  Categories }o--|| Teams : configured_routing
  Tickets }o--|| AspNetUsers : customer
  Tickets }o--o| AspNetUsers : assigned_agent
  Tickets }o--o| AspNetUsers : classification_reviewer
  Tickets }o--o| Categories : original_prediction
  Tickets }o--o| Categories : current_category
  Tickets }o--o| Teams : routed_team
  Tickets ||--o{ TicketComments : conversation
  Tickets ||--o{ TicketHistory : audit
  TicketComments }o--|| AspNetUsers : author
  TicketHistory }o--o| AspNetUsers : changed_by
  Teams { int Id PK string Name UK }
  Categories { int Id PK string Code UK string DisplayName int AssignedTeamId FK }
  Tickets {
    int Id PK
    string TicketNumber UK
    string Title
    string Description
    string CustomerId FK
    int PredictedCategoryId FK
    int CurrentCategoryId FK
    int AssignedTeamId FK
    string AssignedAgentId FK
    int Status
    bool NeedsReview
    datetime ClassificationReviewedAtUtc
    string ClassificationReviewedByUserId FK
    string ModelVersion
    float PredictionScore
    bool IsDemo
    datetime CreatedAtUtc
    datetime UpdatedAtUtc
    guid Version
  }
  TicketComments { int Id PK int TicketId FK string AuthorId FK string Message datetime CreatedAtUtc }
  TicketHistory { int Id PK int TicketId FK string ChangedByUserId FK string EventType string OldValue string NewValue datetime CreatedAtUtc }
```

Identity also creates roles, user-role links, claims, tokens and login tables. `AppUser.TeamId` is nullable. Foreign keys prevent orphaned references. Nullable ticket category/team/agent/reviewer fields support missing-model tickets. UTC `DateTime` values are stored through SQLite; the browser displays local time. Unique indexes cover ticket numbers, category codes and team names; indexes cover ownership/time, team/status, review state and ticket comment/history time. A GUID concurrency token turns competing edits/claims into HTTP 409 rather than silently overwriting another handler.

```mermaid
stateDiagram-v2
  [*] --> Open
  Open --> InProgress : assigned agent / admin
  InProgress --> Resolved : assigned agent / admin
  Resolved --> Closed : assigned agent / admin
```

Classification review is independent: every new ticket starts with `NeedsReview=true`. An assigned agent or admin accepts/corrects the current category, sets reviewer/time, routes to its configured team, and clears any now-ineligible assignment. `PredictedCategoryId` remains unchanged. Every correction, assignment, comment, routing and status action produces history in the same SaveChanges transaction. Customers can request another category review, including on closed tickets; this does not reopen ticket status. Closed conversations are read-only. Status changes only move one step forward.

| Operation | Customer | Agent | Admin |
|---|---|---|---|
| List/detail/dashboard/export | Own tickets | Current team tickets | All tickets |
| Create ticket | Yes | No | No |
| Claim | No | Unassigned current-team ticket | No |
| Comment | Own open conversation | Claimed by that agent | Any open conversation |
| Category review / status | No | Claimed by that agent | Any ticket |
| Request category review | Own tickets | No | No |
| Manage memberships/mappings/teams | No | No | Yes |

Team membership is read from the database per request, so moving an agent takes effect without waiting for an old cookie to expire. Mapping changes reroute all existing tickets for the current category. Membership changes release incompatible assignments. A ticket routed out of an agent's team disappears from that team's queue.

API groups: `/api/auth/{csrf,login,logout,me}`, `/api/tickets`, `/api/tickets/{id}`, suffixes `/comments`, `/claim`, `/status`, `/category-review`, `/request-review`; `/api/catalog`; `/api/admin/{agents,teams,categories}`; `/api/reports/{dashboard,export}`. See controller source for request DTOs. List supports page/pageSize (maximum 100), status, needsReview, categoryId, unassigned and title/number search. CSV includes model version, original/current category, review state and fixture labels; cells are quoted and spreadsheet formula prefixes neutralized.

Cookie authentication is HttpOnly + SameSite Strict; production requires secure cookies over HTTPS. Unsafe controller requests use ASP.NET's antiforgery filter, including login. The local Angular proxy avoids cross-origin cookies/CORS. Demo credentials/seeding are development only. EF migrations are committed; local databases, datasets and binaries are ignored. This local study has no email, payment actions, financial-advice engine, cloud deployment, or background retraining.
