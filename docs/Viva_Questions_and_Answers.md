# Viva Questions and Answers

## AI-Based Smart Helpdesk and Ticket Management System

Automated classification and human feedback for simulated banking support

Prepared from the project source code, configuration, methodology, and saved reports on 15 December 2026.

120 questions with speaking-ready answers, technology notes, a demonstration guide, and source references.

## How to use this guide

Read the introduction and quick facts first. Practise explaining the complete ticket workflow without looking at the code. Then prepare the questions in Sections 1–12, paying special attention to machine learning, permissions, evaluation, and limitations. The answers describe this repository; suggestions for future development are explicitly identified.

The reported experiment results and earlier application test results are historical evidence in the repository. The current setup scripts target Windows, but STATUS.md says Windows runtime execution remains unverified. Creating this guide did not rerun the application, training, or test suites.

## A one-minute project introduction

“My project is an AI-based smart helpdesk for simulated banking support. Customers submit tickets, and an offline-trained ML.NET text classifier predicts one of eight banking categories from the description. The system routes the ticket to a configured support team. Agents claim tickets, review or correct their categories, communicate with customers, and move tickets through Open, In Progress, Resolved, and Closed. Administrators manage teams, agent memberships, and category routing. Angular provides the interface, ASP.NET Core implements the API and business rules, and EF Core stores application data in SQLite. The project preserves original predictions and human corrections for auditing and future offline retraining. On the reserved eight-category BANKING77 test subset, the saved reports show 97.19% classification accuracy. Every new ticket still requires human category review.”

## Quick facts to remember

| Item | Project-specific answer |
| --- | --- |
| Application scope | Local academic project for simulated banking helpdesk support |
| Main languages | C# for API/training; TypeScript for frontend; Python for data preparation; PowerShell for setup |
| Frontend | Angular 21.2.26, Material/CDK 21.2.14, TypeScript 5.9.3, SCSS |
| Backend | ASP.NET Core on .NET 10; Identity and EF Core package versions 10.0.15 |
| Database | SQLite through Entity Framework Core |
| ML library and trainer | ML.NET 5.0.1; multiclass SdcaMaximumEntropy |
| Input to classifier | Ticket description only |
| Dataset | Eight selected intents from PolyAI BANKING77 |
| Final data splits | 930 training, 233 validation, 320 test; test has 40 examples per class |
| ML test results | Accuracy 97.1875% (311/320); macro-F1 approximately 0.9719 |
| Baseline test results | Accuracy 68.4375% (219/320); macro-F1 approximately 0.7856 |
| Authentication | ASP.NET Core Identity cookies and antiforgery protection |
| Roles | Customer, Agent, Admin |
| Ticket lifecycle | Open → InProgress → Resolved → Closed |
| Human feedback | Persisted review/correction; no automatic online model update |
| Local addresses | UI http://127.0.0.1:4200; API http://127.0.0.1:5080 |
| Model deployment | model.zip with matching metadata.json; restart API after retraining |
| Verification boundary | Recorded Mac results; Windows setup exists but runtime verification is not established in STATUS.md |

## Guide contents

1. Project overview and objectives — Q1–Q10
2. Technologies and design choices — Q11–Q20
3. Architecture, API, and source code — Q21–Q30
4. Complete ticket workflow and business rules — Q31–Q40
5. Database and data consistency — Q41–Q50
6. Machine learning and NLP fundamentals — Q51–Q60
7. Dataset preparation and training — Q61–Q70
8. Evaluation, results, and research defence — Q71–Q80
9. Authentication, authorization, and security — Q81–Q90
10. Angular frontend and user experience — Q91–Q100
11. Testing, setup, and troubleshooting — Q101–Q110
12. Challenging questions, limitations, and future work — Q111–Q120

# 1. Project overview and objectives

### Q1. What is the full title of your project?

The project is “AI-Based Smart Helpdesk and Ticket Management System with Automated Classification and Human Feedback.” It combines ticket management with an offline-trained classifier and a human review process. The demonstration domain is banking support, and the interface uses the brand name Resolve.

### Q2. What problem does the project solve?

Support requests often need someone to read them and decide which team should handle them. This project predicts the request category from its description and routes it to a configured team. It also provides ownership, conversations, status tracking, category correction, and history in one application.

### Q3. What are the main objectives?

The objectives are to automate initial classification, route tickets consistently, enforce role-based access, support human correction, and keep an audit trail. A separate research objective is to compare the trained classifier against an explicit keyword baseline using reproducible data preparation and held-out evaluation.

### Q4. Who uses the application?

There are three roles. Customers create and follow their own tickets. Agents see their current team's tickets and claim a ticket before handling it. Administrators see all tickets, review classifications, and configure teams, category routing, and agent memberships. These permissions are enforced by the server.

### Q5. What are the main modules?

The main modules are authentication, ticket creation and listing, classification and routing, agent claims, comments, category review, status tracking, administration, dashboards, and CSV export. Offline components prepare the dataset, train and save the ML model, and generate evaluation reports. Automated tests verify important workflows and access rules.

### Q6. Where exactly is artificial intelligence used?

AI is used when the saved ML.NET model reads a new ticket description and predicts a category. That prediction is mapped to a database category and its configured support team. Claims, status transitions, access checks, and team mappings are ordinary application logic rather than learned behavior.

### Q7. How is this different from a basic ticket management system?

In addition to recording and tracking tickets, it predicts the initial category, routes the request, and preserves the model version and prediction. Human reviewers can accept or correct the category without overwriting the original prediction. The repository also contains a reproducible comparison of ML classification with keyword rules.

### Q8. What does “human feedback” mean here?

An authorized agent or administrator accepts or corrects a ticket's current category. The system records the review, time, reviewer, and history, and updates routing if necessary. Customers can request another category review. This feedback is stored for future curated offline retraining; it does not immediately train or change the running model.

### Q9. Is this connected to a real bank or payment system?

No. It is a simulated banking support application for an academic demonstration. It manages support text, categories, teams, and conversations. It does not execute payments, cancel bank transfers, access customer bank balances, or provide financial advice. A category such as cancel_transfer describes a support intent, not an executed banking action.

### Q10. What is your project's main contribution?

Its contribution is the integration of evaluated text classification with a usable, permission-controlled helpdesk workflow and traceable human corrections. The research evidence is an eight-intent BANKING77 comparison. I would describe this as an applied engineering and experimental contribution rather than claim a new ML algorithm or production banking system.

Source references: README.md; docs/architecture.md; docs/methodology.md; src/SmartHelpdesk.Api/Services/TicketService.cs.

# 2. Technologies and design choices

### Q11. Which technologies and languages are used?

The backend uses C#, ASP.NET Core, ASP.NET Core Identity, and EF Core with SQLite. The frontend uses TypeScript, Angular, Angular Material, HTML templates, and SCSS. ML.NET performs training and inference, and CsvHelper reads CSV files in the trainer. Python's standard library prepares data; PowerShell scripts manage Windows setup and verification.

### Q12. Why did you choose ASP.NET Core?

ASP.NET Core provides HTTP controllers, dependency injection, authentication, authorization, validation, middleware, and integration with EF Core. It also allows the API and ML components to share C# contracts. This reduces integration work and keeps business rules and inference within the same application ecosystem.

### Q13. Why use Angular for the frontend?

Angular provides components, routing, forms, dependency injection, and an HTTP client in one framework. The application needs several role-dependent screens that share authentication and API access. Its standalone components and typed interfaces help organize those screens, while Angular Material supplies consistent controls.

### Q14. What is TypeScript, and why is it useful here?

TypeScript adds static typing to JavaScript. Interfaces such as User, Ticket, Catalog, and Dashboard describe the expected API data in the frontend. This helps catch many development errors and improves editor support. Types do not validate an incoming request at runtime, so the backend still validates and authorizes every operation.

### Q15. What is Angular Material used for?

Angular Material supplies controls such as buttons, form fields, inputs, selects, and progress bars. The application combines these with custom SCSS for its layout, ticket views, and dashboard. The dashboard charts are built from template elements and CSS; a separate charting library is not listed in the frontend dependencies.

### Q16. Why did you choose SQLite?

SQLite stores the database in a local file and requires no separate database server. That suits a portable academic demonstration and simplifies setup. It supports relational data and transactions through EF Core. For a larger multi-instance deployment, I would evaluate a server database such as PostgreSQL or SQL Server and measure the workload.

### Q17. What is Entity Framework Core?

EF Core is an object-relational mapper. It maps classes such as Ticket and Category to database tables, translates LINQ queries, tracks entity changes, and persists them. HelpdeskDbContext defines relationships, indexes, and concurrency behavior. Migrations record the schema changes required to create or update the database.

### Q18. Why use ML.NET instead of a Python prediction server?

ML.NET lets the trainer and API share C# input/output contracts and load a serialized pipeline directly. The application does not need a second prediction service or a paid API. Python is still used where it is convenient for reproducible CSV preparation. This choice fits the project scope; it does not establish superiority over Python libraries.

### Q19. Does this project need an LLM, paid API, GPU, or cloud service?

The implemented classifier uses local ML.NET text features and an SDCA maximum entropy model. It does not call an LLM or paid prediction API, and it does not require a GPU. Initial SDK, package, and dataset downloads need internet. Once prepared, the application uses local database and model files.

### Q20. Which software versions should you mention in the viva?

Mention the versions pinned by this repository: .NET SDK 10.0.404, Identity/EF packages 10.0.15, ML.NET 5.0.1, Angular 21.2.26, Angular Material 21.2.14, and TypeScript 5.9.3. The Windows setup recommends Node.js 24.x and Python 3.12. These are project configuration facts, not claims about the newest available releases.

Source references: global.json; Directory.Build.props; src/*/*.csproj; src/smart-helpdesk-ui/package.json; scripts/README.md.

# 3. Architecture, API, and source code

### Q21. Explain the system architecture.

The browser runs Angular and calls relative /api URLs. A development proxy forwards those calls to ASP.NET Core. Controllers receive requests, TicketService enforces workflow and permissions, EF Core accesses SQLite, and SavedModelClassifier loads the local ML model. A separate offline trainer produces the model and research reports from prepared BANKING77 data.

### Q22. What are the projects in the solution?

SmartHelpdesk.Api contains controllers, services, entities, authentication, and persistence. SmartHelpdesk.ML contains the shared ML contracts and pipeline definition. SmartHelpdesk.Trainer is the console program for training and evaluation. SmartHelpdesk.Tests contains backend integration tests. The separate smart-helpdesk-ui directory contains the Angular application.

### Q23. What is a REST API, and which HTTP methods are used?

A REST-style API exposes resources through URLs and uses HTTP methods to express operations. This project uses GET for reading, POST for creating tickets and actions such as comments or claims, PATCH for ticket status, and PUT for team mappings and memberships. Responses use JSON, except the CSV download and empty success responses.

### Q24. Which API endpoints are important?

Authentication is under /api/auth, tickets under /api/tickets, shared teams/categories under /api/catalog, administration under /api/admin, and dashboard/export under /api/reports. Ticket actions include /comments, /claim, /status, /category-review, and /request-review. GET /api/health returns a simple status response; it does not verify model readiness or database health.

### Q25. What is dependency injection, and how is it used?

Dependency injection supplies a class's dependencies through the framework rather than constructing them inside the class. Controllers receive TicketService or database services, and TicketService receives ITicketClassifier, HelpdeskDbContext, and UserManager. This keeps responsibilities clear and allows tests to replace the classifier with a controlled implementation.

### Q26. What is the difference between singleton and scoped services here?

The classifier is a singleton, so the API shares one classifier instance across requests. TicketService and the EF Core context are scoped to a request, which suits request-specific database work. Because the shared PredictionEngine is not thread-safe, the classifier serializes loading and prediction with a lock.

### Q27. Why separate controllers from TicketService?

Controllers handle routes, request DTOs, authorization attributes, and HTTP responses. TicketService centralizes ticket visibility, claims, classification review, workflow, and history. This keeps important rules in one place and helps ensure that different endpoints apply consistent business behavior.

### Q28. What is a DTO, and how are inputs validated?

A data transfer object describes request or response data at the API boundary. This project uses records such as CreateTicketRequest and ReviewRequest. Data annotations enforce required fields, lengths, and numeric ranges, while explicit checks handle whitespace and business rules. For example, title length is 3–160 and description length is 10–6000 characters.

### Q29. What are middleware and exception handling doing here?

Middleware runs around requests in the ASP.NET Core pipeline. Program.cs configures rate limiting, authentication, authorization, security headers, and exception handling. ApiException becomes an appropriate problem response, EF concurrency failures become 409, and unexpected failures are logged while returning a generic 500 message to the caller.

### Q30. Why use async/await and LINQ?

Async/await allows database operations to wait without occupying a request thread unnecessarily. LINQ expresses filters, projections, ordering, and pagination against EF Core entities. For example, ticket listing first applies the user's visibility restrictions, then filters and paginates. The classifier's CPU prediction itself is synchronous and protected by a lock.

Source references: SmartHelpdesk.sln; src/SmartHelpdesk.Api/Program.cs; src/SmartHelpdesk.Api/Controllers/; src/SmartHelpdesk.Api/Services/.

# 4. Complete ticket workflow and business rules

### Q31. Explain what happens when a customer submits a ticket.

The API authenticates the customer and validates the title and description. TicketService passes the trimmed description to the classifier, looks up the predicted category, and uses its configured team. It creates an Open ticket with NeedsReview=true, stores prediction metadata and history, and saves it. If classification is unavailable, the ticket still saves for manual review.

### Q32. Which categories are supported, and where are they routed initially?

The eight supported codes and initial mappings are listed below. Administrators may change the category-to-team mappings without retraining the classifier because the model predicts category codes rather than team names.

| Category code | Initial support team |
| --- | --- |
| card_arrival | Cards Support |
| card_not_working | Cards Support |
| pending_card_payment | Payments Support |
| declined_card_payment | Payments Support |
| pending_transfer | Transfers Support |
| cancel_transfer | Transfers Support |
| cash_withdrawal_charge | ATM Support |
| passcode_forgotten | Account Support |

### Q33. What is the difference between classification, routing, and claiming?

Classification predicts the issue category from the description. Routing maps that category to a support team using database configuration. Claiming assigns an unclaimed team ticket to an individual agent who belongs to that team. The ML model performs classification; the database mappings and service rules handle routing and claiming.

### Q34. Why must an agent claim a ticket before editing it?

Claiming establishes responsibility and prevents agents from changing tickets handled by someone else. An agent must belong to the routed team and be the assigned agent to comment, review a category, or update status. A second claim on an already assigned ticket returns a conflict. Administrators can handle tickets without using the agent claim operation.

### Q35. What is the ticket lifecycle?

The status sequence is Open → InProgress → Resolved → Closed. The service permits only the next status in that sequence, so skipping steps, moving backward, or reopening is rejected. Only the assigned eligible agent or an administrator can change status. Closed tickets cannot be claimed or commented on.

### Q36. Why are status and category-review state separate?

Status describes progress toward resolving the support request. NeedsReview describes whether the category needs human attention. Every new ticket starts in Open with NeedsReview=true. A customer can request another category review even after resolution or closure, and that request does not reopen the ticket or change its status.

### Q37. What happens when a category prediction is corrected?

The reviewer selects a supported category. The service updates CurrentCategoryId, routes to that category's configured team, records reviewer/time and history, and sets NeedsReview=false. If the assigned agent is no longer eligible for the routed team, the assignment is cleared. PredictedCategoryId remains unchanged so the original model output is preserved.

### Q38. What happens when an administrator changes mappings or team membership?

A category mapping change reroutes existing tickets whose current category matches that mapping and releases incompatible agent assignments. Moving an agent to another team also releases assignments that no longer fit. TicketService reads the user's current team from the database per request, so team visibility changes do not wait for the authentication cookie to expire.

### Q39. What is stored in comments and audit history?

Comments store the ticket, author, message, and creation time. History stores events such as creation, prediction, claim, correction, routing, status change, review request, and assignment removal, with old/new values where relevant. Business changes and their history entries are saved together. This is application audit history; it is not a cryptographically tamper-proof log.

### Q40. What happens when the model is missing, corrupt, or returns an unknown label?

The classifier returns no usable classification if loading or prediction fails. An output code absent from the category table also leaves the ticket unclassified. The customer request still saves with NeedsReview=true and no routed category/team, making it visible to administrators for manual categorization. Keyword rules are never used as an API fallback.

Source references: src/SmartHelpdesk.Api/Services/TicketService.cs; src/SmartHelpdesk.Api/Services/Classifier.cs; src/SmartHelpdesk.Api/Controllers/AdminController.cs.

# 5. Database and data consistency

### Q41. What are the main database entities?

The custom entities are AppUser, Team, Category, Ticket, TicketComment, and TicketHistory. AppUser extends IdentityUser with optional team membership. ASP.NET Core Identity also creates its standard role, user-role, claim, login, and token tables. HelpdeskDbContext exposes the application sets and configures relationships and indexes.

### Q42. Explain the important database relationships.

A customer can own many tickets. A category belongs to a configured support team, and many tickets can reference a category or team. A ticket may reference one assigned agent, one original predicted category, one current category, and one classification reviewer. Each ticket has many comments and history entries, each linked to its author or actor when available.

### Q43. Why store both PredictedCategoryId and CurrentCategoryId?

PredictedCategoryId preserves the original model suggestion, while CurrentCategoryId represents the category used after any review. Separating them supports audit, comparison, routing, and future feedback curation. Replacing the original prediction during correction would lose evidence of what the model actually predicted.

### Q44. Why are several foreign keys nullable?

A newly saved ticket may have no usable classification if the model is unavailable, so category and team references must allow null. A ticket can also remain unclaimed, and a classification may not yet have a reviewer. These nullable relationships represent valid workflow states rather than broken database references.

### Q45. What is the difference between a primary key and a foreign key?

A primary key identifies a row, such as Ticket.Id. A foreign key connects that row to another entity, such as Ticket.CustomerId linking to an Identity user. Referential constraints help prevent orphaned references. TicketNumber is a separate human-facing identifier with a unique index; it is not the ticket's primary key.

### Q46. What indexes are defined, and why?

Unique indexes cover team names, category codes, and ticket numbers. Other indexes cover customer with creation time, routed team with status, review state, and comment/history ticket-time combinations. These support common filters and relationship lookups. Indexes improve selected reads but also consume storage and add work to writes.

### Q47. How are schema creation and updates handled?

EF Core migrations describe the schema and are committed to the repository. Development startup applies migrations before optional seeding, and setup also runs database update commands. Production deployment would apply migrations explicitly. Updating the C# classes alone does not safely update an existing deployed schema; the corresponding migration is required.

### Q48. How does the project handle concurrent updates?

Ticket.Version is a GUID concurrency token. When a tracked ticket changes, SaveChangesAsync generates a new version; EF compares the original version in the update condition. If another request changed the row after it was read, EF raises a concurrency exception and the API returns 409. This is server-side optimistic concurrency; requests do not include a client ETag/version contract.

### Q49. Are ticket changes and history saved atomically?

The service adds the history entries and ticket modifications before a single SaveChangesAsync call. EF Core's normal relational transaction behavior keeps those changes together for that save. If persistence fails, the operation should not leave a saved status change without its corresponding history from that same transaction.

### Q50. How are dates, ticket numbers, and demo records represented?

Application timestamps use UTC, and the browser displays local time. New ticket numbers use HD- followed by 12 uppercase hexadecimal characters derived from a GUID, with a unique database index. Seeded fixtures use DEMO-001 through DEMO-008 and IsDemo=true. These fixtures have manual categories and no fabricated prediction scores.

Source references: src/SmartHelpdesk.Api/Data/Entities.cs; src/SmartHelpdesk.Api/Data/HelpdeskDbContext.cs; src/SmartHelpdesk.Api/Data/DemoSeeder.cs; src/SmartHelpdesk.Api/Migrations/.

# 6. Machine learning and NLP fundamentals

### Q51. What type of machine learning problem is this?

It is supervised multiclass text classification, also called intent classification. Each training message has one known category label, and the model learns to assign an incoming description to one of eight categories. It is not regression, clustering, or multilabel classification: the implemented model returns one predicted intent per description.

### Q52. What are NLP and text featurization?

Natural language processing applies computational methods to human language. Text featurization converts a description into numeric features that a classifier can use. The project calls ML.NET FeaturizeText with its defaults and stores the fitted transformation in the model pipeline. It does not implement a custom tokenizer, embedding model, or hand-coded TF-IDF pipeline.

### Q53. What exact pipeline is used?

The pipeline maps Label strings to keys, transforms Description into a Features vector with FeaturizeText, trains multiclass SdcaMaximumEntropy, and maps PredictedLabel back to a readable string. The saved pipeline includes learned preprocessing and the classifier. Settings include seed 42, at most 100 iterations, and one training thread.

### Q54. What is SDCA maximum entropy?

SDCA stands for Stochastic Dual Coordinate Ascent, an optimization method. In this project, SdcaMaximumEntropy trains a multiclass maximum entropy linear classifier, commonly understood as multinomial logistic classification. It learns weights over text features to distinguish intents. The project uses the library implementation rather than deriving or implementing the optimizer itself.

### Q55. Why choose this model?

It is a practical classical model for a small labeled text dataset, trains locally on a CPU, and integrates directly with .NET. It provides a compact saved pipeline and fast inference in the recorded experiment. The project compares it with a keyword baseline; it does not experimentally compare every alternative classifier or establish that SDCA is universally best.

### Q56. What are features and labels in your project?

The feature source is the ticket Description, transformed into a numeric vector named Features. The label is the known BANKING77 category code during training. The TicketInput class exposes Description and Label, while TicketPrediction exposes the predicted category and score vector. Customer identity, status, team, and title are not model features.

### Q57. Why is the ticket title excluded from classification?

The experiment and runtime classifier consistently use the description only. This aligns the application input with the BANKING77 message-based training design and keeps the comparison controlled. The title is still stored, displayed, and searchable. Adding it as a model input would require a documented new design and evaluation.

### Q58. What is the difference between training and inference?

Training fits preprocessing and classifier parameters from labeled examples and saves the resulting pipeline. Inference loads that saved pipeline and predicts a category for a new description. Training occurs in SmartHelpdesk.Trainer; the API performs inference through SavedModelClassifier and does not fit a model during ticket submission.

### Q59. How is the trained model saved and loaded?

The trainer uses ML.NET Model.Save to write model.zip and creates metadata.json containing its version, hash, settings, and dataset information. The API loads the pipeline on the first prediction that can use it and caches a PredictionEngine. It verifies the model's SHA256 against metadata. After replacing the trained model, restart the API to use the new version reliably.

### Q60. What does the prediction score mean, and can it detect unknown intents?

The API stores the maximum value in the model's score vector. It has not validated this value as a calibrated probability of correctness. There is no verified unknown-intent detector or automatic score threshold in the implemented policy. A valid model can confidently map unrelated text into one of the eight known classes; every new ticket therefore awaits human review.

Source references: src/SmartHelpdesk.ML/Contracts.cs; src/SmartHelpdesk.Trainer/Program.cs; src/SmartHelpdesk.Api/Services/Classifier.cs; docs/methodology.md.

# 7. Dataset preparation and training

### Q61. Which dataset is used, and why?

The project uses eight intents from PolyAI BANKING77, a labeled banking intent dataset. It provides real research messages suitable for evaluating the selected support categories. The source revision and SHA256 hashes are pinned, and attribution is recorded in the manifest. The repository identifies the data license as CC BY 4.0.

### Q62. Does the model support all 77 BANKING77 categories?

No. It supports only the eight codes defined in ModelPipeline.Categories. The name BANKING77 describes the source dataset, not the number of supported model outputs. Supporting more intents would require changing the category set, preparing corresponding data, retraining, updating application catalog/seeding as needed, and evaluating the expanded problem.

### Q63. What are the dataset sizes?

The original sources have 10,003 training and 3,080 test rows. Filtering the eight classes initially selects 1,164 training and 320 test rows. One duplicate training example is removed. The final experiment uses 930 training, 233 validation, and 320 reserved test examples, with exactly 40 test messages for each category.

### Q64. What does prepare_data.py do?

It downloads or reads pinned train/test CSV files, validates hashes and headers, filters the eight classes, and audits blank, duplicate, conflicting, and overlapping messages. It then creates deterministic train/validation splits and preserves the filtered original test source. It writes prepared CSVs and a manifest containing policies, counts, source revision, and file hashes.

### Q65. How are duplicates and conflicting labels handled?

Audit keys casefold text and collapse whitespace, while preserving original text as ML input. All messages with conflicting labels are removed; within each source, the first duplicate is retained. If normalized text appears in both original sources, the test copy wins and the training copy is removed. The observed selected subset contained one duplicate training row and no label conflicts.

### Q66. How are training and validation splits made reproducible?

Within each category, messages are sorted by SHA256 of the prefix 42: plus normalized text. Approximately the first rounded 20% become validation and the remainder training. This gives deterministic stratified splits without depending on a particular random shuffle implementation. Assertions ensure no normalized-message overlap between the resulting splits.

### Q67. What is data leakage, and how do you prevent it?

Leakage occurs when information that should be unavailable during training influences the learned system or model selection. The project separates duplicate messages across splits, fits featurization and label mapping only on training data, and reserves the original filtered test file. Initial model/baseline choices are recorded before final evaluation. A new experiment must account for the test results now being known.

### Q68. Why have both validation and test datasets?

Training fits the model, validation inspects initial choices, and the reserved test set measures the frozen approach. This project records one initial validation comparison without a hyperparameter search, then evaluates fixed choices on the reserved test source. The final saved model is trained on the 930 training examples, not refitted on training plus validation.

### Q69. What training settings and smoke checks are used?

The full model uses seed 42, one training thread, and a maximum of 100 SDCA iterations. Smoke training uses 12 real training examples from each class, totaling 96, to check that training and serialization work. A separate-process prediction reloads the saved pipeline, showing that inference works beyond the original training process.

### Q70. What does model metadata contain, and why keep hashes?

Metadata records the algorithm, seed, iterations, thread count, description-only input, training count, categories, timestamp, dataset manifest, and SHA256. The version starts with banking8- followed by the first 12 hash characters. Hashes help identify the exact model and data files and detect accidental mismatch. They do not by themselves prove source trust or replace evaluation.

Source references: scripts/prepare_data.py; src/SmartHelpdesk.Trainer/Program.cs; artifacts/reports/dataset-manifest.json; artifacts/models/metadata.json; docs/experiment-freeze.json.

# 8. Evaluation, results, and research defence

### Q71. What is the keyword baseline?

It is a separate, fixed ordered rule classifier using words or fragments associated with passcodes, ATM charges, transfers, card payments, delivery, and card failure. If no rule matches, it returns unclassified. It receives the same description input as the ML model. It exists for comparison and is never used by the API classifier or as a fallback.

### Q72. What are your main test results?

On 320 reserved eight-category test examples, the ML model achieves accuracy 0.971875, or 97.19% rounded, and macro-F1 about 0.9719. The keyword baseline achieves 68.44% accuracy and macro-F1 about 0.7856. These are recorded results from the earlier development machine, not new measurements produced while preparing this guide.

### Q73. How is accuracy calculated? How many predictions were correct?

Accuracy is the number of correct predictions divided by the total evaluated examples. The ML result is 311/320 = 97.1875%, so nine test examples were incorrect. The baseline result is 219/320 = 68.4375%. Baseline unclassified cases count as incorrect rather than being removed from the accuracy denominator.

### Q74. What are precision, recall, and F1 score?

For a selected class, precision = TP/(TP+FP) measures how often predictions of that class are correct. Recall = TP/(TP+FN) measures how many true class examples are found. F1 = 2PR/(P+R) balances both. The trainer uses zero when the relevant denominator is undefined and calculates these metrics separately for each class.

### Q75. What is macro-F1, and why report it?

Macro-F1 is the unweighted mean of the eight per-class F1 scores, giving every intent equal weight. It helps reveal weaknesses that an overall correct-count metric can obscure. The trainer explicitly calculates it from TP, FP, and FN; it does not substitute ML.NET MacroAccuracy or simply average overall precision and recall.

### Q76. What does the confusion matrix show?

Rows represent true categories, and columns represent predicted categories, with an extra unclassified column. Diagonal counts are correct predictions; off-diagonal counts show confusion. For example, pending_card_payment has 37 correct out of 40, with three errors distributed across other card categories. passcode_forgotten has 40 correct out of 40 in this particular test.

### Q77. How much better is ML than the baseline?

The absolute test accuracy improvement is 97.1875 − 68.4375 = 28.75 percentage points. Macro-F1 improves by approximately 0.1863. This supports the selected model over these particular frozen rules on this test subset. It does not prove superiority over all rule systems, other ML models, or real production workloads.

### Q78. Why can the baseline's macro-F1 be higher than its accuracy?

They summarize different quantities. Accuracy counts correct predictions over all examples, including unclassified results. Macro-F1 averages class-specific balances of precision and recall. A conservative baseline can have good precision for predictions it does make while failing to classify many messages, so there is no requirement that its macro-F1 equal or fall below accuracy.

### Q79. What latency was measured, and what does it exclude?

The saved ML test report records warm prediction mean 0.04694 ms, median 0.0379 ms, and p95 0.1044 ms on Arm64 macOS. Each method receives 30 warmup calls before a sequential test pass. Timing excludes model loading, engine creation, HTTP, database access, and rendering. It therefore measures warm model inference rather than full ticket-creation latency or concurrent throughput.

### Q80. Is 97.19% the accuracy of the entire application?

No. It is classification accuracy for the eight-intent BANKING77 test subset. It does not measure security, resolution quality, customer satisfaction, uptime, all 77 intents, or out-of-domain performance. Dashboard counts describe visible application tickets, including labeled demo fixtures; they are separate from the research reports. No confidence interval or external production validation is reported.

Source references: artifacts/reports/test-ml.json; artifacts/reports/test-baseline.json; artifacts/reports/validation-ml.json; src/SmartHelpdesk.Trainer/Program.cs; src/SmartHelpdesk.Trainer/KeywordBaseline.cs.

# 9. Authentication, authorization, and security

### Q81. How is authentication implemented?

ASP.NET Core Identity manages users, password verification, roles, and lockout. A successful login issues the SmartHelpdesk.Auth cookie. Later requests use that cookie to identify the signed-in user. The cookie has a four-hour expiration span with sliding renewal; this project does not use JWT bearer authentication or store authentication tokens in localStorage.

### Q82. What is the difference between authentication and authorization?

Authentication establishes who the user is. Authorization determines whether that user may perform an operation on a resource. Logging in is authentication; checking that a customer owns a ticket or that an agent belongs to its team is authorization. The application uses both role attributes and resource-specific checks in TicketService.

### Q83. How do you prevent a customer from accessing another customer's ticket?

TicketService.Visible limits customers to rows with their own CustomerId. Detail and mutation operations retrieve tickets through this visibility rule. A ticket outside that scope returns a visibility-safe 404, so guessing its ID does not expose its existence. Dashboard and CSV export apply the same visibility scope.

### Q84. How are passwords and repeated login failures handled?

Identity stores password hashes rather than plaintext passwords. Configuration requires a minimum length of 12 and unique email addresses. Five failed access attempts cause a five-minute lockout. The login endpoint also uses an IP-based fixed-window limit of 30 requests per minute, with rejected requests returning 429. Demo credentials are public development fixtures only.

### Q85. What is CSRF, and how is it prevented?

Cross-site request forgery tricks a browser into making an unwanted authenticated request using cookies. ASP.NET antiforgery validates state-changing controller requests, including login. The client first gets /api/auth/csrf, retains the antiforgery cookie, and sends the request token in X-XSRF-TOKEN. Angular uses its standard XSRF behavior for relative /api requests, with tokens refreshed after login/logout.

### Q86. Why is the auth cookie HttpOnly but XSRF-TOKEN is readable?

HttpOnly prevents JavaScript from reading the authentication cookie. The XSRF-TOKEN cookie is intentionally readable so Angular can copy its request token into the antiforgery header. These cookies have different responsibilities. SameSite Strict restricts cross-site cookie use, and the authentication cookie requires secure transport outside development/testing.

### Q87. Why is CORS not configured for the local demo?

Angular sends relative /api requests to its own origin, and its development proxy forwards them to port 5080. From the browser's perspective the requests stay on the frontend origin, so cross-origin CORS configuration is unnecessary for this arrangement. A production deployment is expected to serve the frontend and proxy API paths from the same origin as well.

### Q88. How are SQL injection and unsafe text display addressed?

Database queries are expressed through EF Core LINQ rather than concatenating user input into SQL. Angular's normal interpolation escapes displayed text, and the project does not need raw HTML rendering for ticket messages. DTO validation also bounds inputs. These are concrete safeguards in this implementation, not proof that the application has undergone a comprehensive security audit.

### Q89. What is CSV formula injection, and what does export do about it?

Spreadsheet tools may interpret text starting with =, +, -, or @ as a formula. The export helper prefixes suspicious values with an apostrophe, also handles leading tab/carriage-return cases, quotes every cell, and doubles embedded quotes. CSV export applies the same ownership/team visibility restrictions as ticket listing.

### Q90. Which HTTP status codes should you explain?

200 indicates a successful read or login, 201 a created ticket, and 204 a successful action with no body. Invalid requests return 400, unauthenticated requests 401, forbidden operations 403, and invisible/missing tickets 404. Invalid transitions and detected concurrent changes return 409, login rate limiting returns 429, and unexpected failures return a generic 500 problem response.

Source references: src/SmartHelpdesk.Api/Program.cs; src/SmartHelpdesk.Api/Controllers/AuthController.cs; src/SmartHelpdesk.Api/Services/TicketService.cs; src/SmartHelpdesk.Api/Controllers/ReportsController.cs; src/smart-helpdesk-ui/src/app/api.ts.

# 10. Angular frontend and user experience

### Q91. How is the Angular application organized?

It uses standalone components bootstrapped with bootstrapApplication. AppComponent provides the shell and navigation, while separate components implement login, dashboard, ticket list/create/detail, and settings. routes.ts defines navigation, shared.ts groups commonly used imports, and api.ts centralizes HTTP access and current-user state.

### Q92. What are standalone components?

Standalone components declare their own dependencies in their imports rather than requiring application NgModules. This project marks its components standalone and provides routing and HTTP services during bootstrap. The approach suits a small application with clear feature screens and keeps each screen's template dependencies visible.

### Q93. How are forms and two-way data binding used?

The UI uses template-driven forms with ngForm and ngModel. Two-way binding synchronizes input values with component properties, such as email/password or ticket title/description. Required, email, and length constraints improve immediate feedback, and buttons disable during submission or invalid form states. The server repeats validation because browser checks can be bypassed.

### Q94. How are HTTP calls and frontend state handled?

The root-provided Api service wraps Angular HttpClient. It converts its Observables to Promises with firstValueFrom, allowing components to use async/await. Current-user state uses an Angular signal, while components track loading, busy, error, and data fields. There is no NgRx store or separate Redux-style state framework in the dependencies.

### Q95. What are route guards, and are they enough for security?

Route guards check authentication before protected screens and restrict customer/admin routes. They redirect users to login, tickets, or dashboard as appropriate. Guards improve navigation and user experience, but a caller can bypass the browser entirely. The backend therefore independently enforces roles, customer ownership, current team, and assigned-agent rules.

### Q96. How does the UI differ for each role?

Customers see My tickets and Create a ticket. Agents see a Team queue and claim/handling controls for eligible tickets. Administrators see All tickets, Review queue, and Configuration. Model details and prediction scores are returned to staff in ticket details; the customer detail response leaves those staff-only prediction fields null.

### Q97. How do searching, filtering, and pagination work?

The API accepts page/pageSize, status, needsReview, categoryId, unassigned, and search parameters. Search checks title or ticket number. It applies visibility first, then filters, counts matching rows, and uses ordered Skip/Take pagination with a maximum page size of 100. The admin review route reuses the listing component with needsReview=true.

### Q98. What does the dashboard display?

It displays visible ticket totals, active requests, reviews awaiting attention, resolved/closed requests, status distribution, category distribution, and recent tickets. Active means Open or InProgress; resolved totals include Resolved and Closed. Counters are scoped to the signed-in user's visible tickets, and a separate demonstration-ticket count identifies fixture contributions.

### Q99. How are loading, errors, and empty states handled?

Components use busy/loading flags, progress indicators, disabled actions, alert messages, and empty queue text. The shared message helper translates HTTP problems into readable messages, including session expiry and API connection failures. Successful actions reload the relevant data; the app does not use a real-time push channel for cross-user updates.

### Q100. How does the frontend handle responsiveness and change detection?

SCSS controls the application shell, tables, cards, and mobile layouts. Historical browser checks include a mobile viewport. The bootstrap explicitly imports zone.js and enables zone-based change detection with event coalescing; several async handlers also mark views for checking. This repository should not be described as a fully zoneless Angular implementation.

Source references: src/smart-helpdesk-ui/src/main.ts; src/smart-helpdesk-ui/src/app/; src/smart-helpdesk-ui/src/styles.scss; src/smart-helpdesk-ui/proxy.json.

# 11. Testing, setup, and troubleshooting

### Q101. What types of testing are included?

Backend xUnit integration tests exercise the ASP.NET Core application with Identity, antiforgery, and isolated SQLite databases. Playwright browser tests cover user-facing workflows. The training scripts also perform smoke training, fresh-process model reload, evaluation, and report generation. The repository records historical builds, browser checks, and visual inspection separately from Windows setup verification.

### Q102. Which business rules do backend tests check?

Tests cover ownership, team visibility, claim-before-edit, category correction and original-prediction retention, routing and assignment cleanup, forward-only statuses, comments/history, review requests, missing-model behavior, unknown labels, dashboard/export/admin access, antiforgery, and CSV escaping. The historical report records 12 passing test cases; one parameterized test contributes multiple cases.

### Q103. Do integration tests prove the ML model's accuracy?

No. Most backend tests inject a stub classifier to keep workflow outcomes controlled. The actual missing-model test retains the real classifier. ML quality is established separately by the trainer's saved-model evaluation on prepared datasets. Fresh-process reload verifies serialization, while the held-out reports measure classification performance; these checks answer different questions.

### Q104. What do the Playwright tests cover?

They cover customer ticket creation, agent claim/review/progress, and customer visibility of the result; admin configuration and mobile rendering; and failed login, an empty customer queue, logout, and session renewal. The repository records three historical browser tests passing. Browser tests need the app running and the configured Chrome browser, or an adjusted Chromium configuration.

### Q105. How do you install and run the project on Windows?

Install the documented Node.js 24.x x64 and Python 3.12 x64 prerequisites, open 64-bit PowerShell at the repository root, and run .\scripts\setup.ps1 followed by .\scripts\start.ps1. If needed, set execution policy only for that terminal as documented. Open http://127.0.0.1:4200 and keep the launcher running; Ctrl+C stops both services.

### Q106. What does setup.ps1 automate?

It installs the pinned local Windows x64 .NET SDK after SHA512 verification, restores locked packages, prepares data, runs smoke and full training/evaluation, builds the backend, applies migrations, runs backend tests, and builds Angular. Startup seeds development accounts when both development environment and SeedDemo=true are enabled. No Docker, global Angular CLI, or separate database server is required.

### Q107. Why lock dependencies and install a local SDK?

NuGet lock files and npm's package-lock.json make dependency restoration more repeatable. global.json pins the SDK, and dotnet.ps1 selects the project-local installation. This reduces differences between development machines. Repeatable dependencies improve reproducibility but do not eliminate platform differences, environment problems, or the need to rerun verification on the target machine.

### Q108. How do you retrain and verify the application?

Run .\scripts\train.ps1 to prepare data, retrain, and regenerate reports, then restart the API. Run .\scripts\verify.ps1 for backend restore/build, migration consistency, backend tests, and Angular build. With the application running, execute npm.cmd run e2e in the UI directory for browser tests. These commands can take time and may need initial network downloads.

### Q109. What would you check if login, API access, or classification fails?

Check that both servers are running, use 127.0.0.1 consistently, and confirm the /api proxy target. For login, check development seeding, credentials, cookies, antiforgery token refresh, and lockout. For missing classification, inspect API logs, Paths:Model, the model ZIP, matching metadata hash, and supported category mappings. A failed classifier should still allow the ticket to save for review.

### Q110. What has actually been verified, and what remains uncertain?

STATUS.md records historical successful Mac builds, 12 backend cases, three Chrome workflows, training, and report consistency checks. Later scripts target Windows 11 x64 and a Windows CI workflow exists, but that status explicitly says Windows execution remains unverified. I would not present the earlier Mac evidence as proof of a successful Windows run or production deployment.

Source references: tests/SmartHelpdesk.Tests/HelpdeskTests.cs; src/smart-helpdesk-ui/e2e/workflow.spec.ts; scripts/README.md; README.md; STATUS.md; .github/workflows/windows.yml.

# 12. Challenging questions, limitations, and future work

### Q111. What if a user writes nonsense, uses another language, or describes two issues?

The classifier still selects a known class for many unrelated or unfamiliar descriptions because it has no verified unknown-intent detector. It was evaluated on the selected BANKING77 subset, not multilingual or multi-issue support. Human review and customer review requests help correct routing. Future work would need suitable data, unknown-intent evaluation, and possibly multilabel or issue-splitting support.

### Q112. Why does every ticket need review if the test accuracy is high?

The high result is limited to 320 selected test messages and does not guarantee correctness on new customer text. A wrong routing decision remains possible, and the prediction score is not calibrated. Universal category review is the implemented safeguard. Technically, review state and status are independent: the service does not block status progress until review is completed.

### Q113. Can you add a new category from the admin screen?

The admin interface manages teams, memberships, and mappings for supported categories; it does not train new intents. Adding a genuinely new intent requires labeled examples, category-set changes, retraining, application catalog updates, and a fresh evaluation design. Creating or renaming a team alone does not expand the model's learned output classes.

### Q114. Why not retrain automatically after each agent correction?

One correction may be mistaken, inconsistent, duplicated, or unsuitable as training data. Automatic immediate learning could degrade performance without review. This project instead retains corrections for future offline curation, training, and evaluation. A production retraining process would need consent, label quality checks, versioning, fresh tests, and a controlled release/rollback process.

### Q115. What are the main scalability bottlenecks?

SQLite's local-file write model, single-process assumptions, and the classifier lock limit growth. Dashboard/export also load visible tickets into memory, which is acceptable for the demonstration but expensive for large histories. Future changes could include a server database, aggregated reporting queries, streamed exports, a prediction-engine pool, and measured load tests.

### Q116. Is the prediction engine thread-safe, and how would you improve throughput?

ML.NET PredictionEngine is not thread-safe, so the singleton classifier uses a lock around initialization and inference. This prevents concurrent use of the same engine but serializes predictions. A future version could use PredictionEnginePool or another concurrency-safe serving design, then benchmark realistic API throughput rather than infer it from single-prediction timings.

### Q117. What would be needed for a production banking deployment?

It would require target-environment testing, HTTPS hosting, controlled user provisioning, secrets/configuration management, backups, monitoring, operational recovery, security/privacy review, and load validation. Model governance would need representative data and monitoring for errors and drift. The current repository is an academic local demonstration and has no evidence of production banking certification.

### Q118. What are the most important future improvements?

Useful directions include evaluated unknown-intent detection, broader intent coverage, curated feedback retraining, multilingual data, real-time updates, and better account provisioning. Operational improvements include a server database, pooled inference, automated deployment, and load testing. Email notifications, SLA tracking, automatic priority assignment, and password-reset screens would be new features rather than existing capabilities.

### Q119. How would you defend the validity and limitations of the experiment?

The strengths are pinned source data, deterministic audited splits, train-only fitted preprocessing, a frozen independent baseline, saved reports, and per-example predictions. Limits include only eight classes, 320 test messages, no uncertainty estimates, no extensive tuning comparison, and no real bank deployment study. Future model selection should not repeatedly reuse the already observed test set as if it were unseen.

### Q120. What did you learn, and what should you say about your own contribution?

Explain the parts you personally implemented and can demonstrate: for example, API rules, database design, Angular screens, ML training/evaluation, or tests. Be ready to trace one ticket through the relevant files and justify a tradeoff such as SQLite or serialized prediction. Describe collaboration or tool assistance honestly; do not claim authorship of work you did not do.

Source references: docs/methodology.md; docs/architecture.md; STATUS.md; src/SmartHelpdesk.Api/Services/Classifier.cs; src/SmartHelpdesk.Api/Controllers/ReportsController.cs.

# Appendix A. Five-minute viva demonstration

Use separate browser profiles or a private window for different roles. Tabs in the same browser profile share the authentication cookie, so logging in as another user can replace the first session.

| Time | Action and explanation |
| --- | --- |
| 0:00–0:40 | Sign in as customer@demo.local. Show dashboard and DEMO labels. Explain that these are application counters rather than model accuracy. |
| 0:40–1:25 | Create “My card delivery is late” with description “My new bank card has not arrived in the mail after three weeks. Where is my card delivery?” Explain description-only classification and initial human-review state. Verify the predicted route. |
| 1:25–2:30 | In a separate profile, sign in as cards@demo.local. If routed to Cards Support, claim the new ticket, accept its category, move Open → In Progress, add a reply, and move to Resolved. If prediction differs, show admin correction and explain the outcome honestly. |
| 2:30–3:05 | Refresh the customer view. Show the reply, status, and history. Request category review and explain that review state does not change ticket status. |
| 3:05–3:55 | Sign in as admin@demo.local. Show the review queue, category correction, team mappings, memberships, and CSV export. Restore any configuration you deliberately change during the demonstration. |
| 3:55–4:35 | Open the saved ML and baseline reports. Explain 930/233/320 splits, 97.19% versus 68.44%, macro-F1, and the confusion matrix. |
| 4:35–5:00 | Show architecture and verification status. State the eight-class scope, historical test environment, missing-model behavior, and future offline retraining. |

Development-only demo password for these accounts: DemoHelpdesk!2026. Demo seeding requires Development and SeedDemo=true. Use fictional information in tickets.

# Appendix B. Commands worth remembering

Run the following from the project root in the documented Windows PowerShell environment unless another directory is stated.

```powershell
# Full first-time setup
.\scripts\setup.ps1

# Launch API and Angular
.\scripts\start.ps1

# Prepare data, retrain, and regenerate evaluation reports
.\scripts\train.ps1
# Restart the API after retraining.

# Build, migration consistency, backend tests, frontend build
.\scripts\verify.ps1

# Run backend tests through the local SDK wrapper
.\scripts\dotnet.ps1 test SmartHelpdesk.sln --no-restore

# Browser tests, with application running
Set-Location src/smart-helpdesk-ui
npm.cmd run e2e
```

Prerequisites, execution-policy guidance, manual downloads, database/model path overrides, and troubleshooting are documented in README.md and docs/environment.md. The current setup scripts target Windows x64.

# Appendix C. Files an examiner may ask you to explain

| File or directory | What to explain |
| --- | --- |
| src/SmartHelpdesk.Api/Program.cs | Service registration, Identity, SQLite, CSRF, rate limiting, middleware, development startup |
| src/SmartHelpdesk.Api/Services/TicketService.cs | Visibility, create/claim, review, routing, status rules, history |
| src/SmartHelpdesk.Api/Services/Classifier.cs | Lazy saved-model load, metadata/hash check, lock, safe classification failure |
| src/SmartHelpdesk.Api/Data/Entities.cs | Users, teams, categories, tickets, comments, audit entities |
| src/SmartHelpdesk.Api/Data/HelpdeskDbContext.cs | Relationships, indexes, concurrency token, save behavior |
| src/SmartHelpdesk.Api/Data/DemoSeeder.cs | Development accounts, supported categories, fixture labeling |
| src/SmartHelpdesk.Api/Controllers/ | Routes, validated request records, authorization, reports/export |
| src/SmartHelpdesk.ML/Contracts.cs | Input/output contracts and actual ML pipeline |
| src/SmartHelpdesk.Trainer/Program.cs | Training, serialization, separate-process prediction, evaluation formulas |
| src/SmartHelpdesk.Trainer/KeywordBaseline.cs | Ordered comparison rules and unclassified outcome |
| scripts/prepare_data.py | Hash-pinned sources, duplicate/conflict audit, deterministic stratified split |
| src/smart-helpdesk-ui/src/main.ts | Standalone bootstrap, HTTP/router providers, zone change detection |
| src/smart-helpdesk-ui/src/app/api.ts | Current-user signal, login/CSRF flow, HTTP wrappers, error handling |
| src/smart-helpdesk-ui/src/app/routes.ts | Authentication and role guards, route-to-screen mapping |
| src/smart-helpdesk-ui/src/app/tickets.ts | Ticket list, create/detail screens, handling controls and refresh |
| tests/SmartHelpdesk.Tests/HelpdeskTests.cs | Isolated SQLite integration fixtures, stub classifier, access/workflow tests |
| src/smart-helpdesk-ui/e2e/workflow.spec.ts | Real browser workflow tests |
| artifacts/reports/ | Dataset provenance, classification metrics, confusion matrices, per-example predictions |
| docs/experiment-freeze.json | Recorded fixed choices before reserved test evaluation |
| STATUS.md | Historical verification evidence and current Windows verification limits |

# Appendix D. Fast revision glossary

| Term | Meaning in this project |
| --- | --- |
| API | HTTP interface connecting Angular to backend functions |
| ORM | Object-relational mapping; EF Core maps entities to SQLite |
| DTO | Data transfer object for request/response boundaries |
| DI | Dependency injection supplies services and supports substitution in tests |
| NLP | Processing text; descriptions become numeric features |
| Intent | The support category expressed by a message |
| SDCA | Stochastic Dual Coordinate Ascent, used to fit the classifier |
| Inference | Predicting with an already trained pipeline |
| Stratification | Preserving class representation when making data splits |
| Leakage | Unintended information flow from evaluation data into training/selection |
| Macro-F1 | Unweighted average of per-class F1 scores |
| CSRF | Cross-site request forgery; mitigated with antiforgery validation |
| RBAC | Role-based access control, supplemented by ownership/team checks |
| Optimistic concurrency | Detecting competing changes using the original row version |
| Model drift | Changes in incoming data or relationships that can reduce performance |
| Human review | Explicit category acceptance/correction; independent of status |

# Appendix E. Claims to avoid in the viva

| Inaccurate claim | Accurate statement for this repository |
| --- | --- |
| “We use ChatGPT or a generative chatbot.” | The model is a local ML.NET text classifier. |
| “All 77 banking categories are supported.” | Eight selected BANKING77 intents are supported. |
| “Corrections instantly retrain the model.” | Corrections are stored for future curated offline retraining. |
| “97.19% is whole-system or real-bank accuracy.” | It is held-out classification accuracy on 320 selected messages. |
| “A score of 0.95 guarantees 95% correctness.” | The score has no validated calibration as correctness probability. |
| “Every ticket is reviewed before any status action.” | Every new ticket is flagged for review; review is not a status-transition prerequisite. |
| “We use JWT, SQL Server, or a Python prediction API.” | The implementation uses Identity cookies, SQLite, and in-process ML.NET. |
| “Keyword rules handle missing models.” | Missing models produce saved tickets for manual admin review. |
| “A new team teaches the model a new intent.” | Team mappings are configurable; new intents require training and evaluation. |
| “The recorded results prove Windows or production readiness.” | Earlier execution was on Mac; Windows runtime remains unverified in STATUS.md. |
| “The system cancels transfers or changes bank accounts.” | Those are support labels; no actual banking transactions are executed. |
| “The classifier can reject all unrelated requests.” | There is no verified unknown-intent rejection mechanism. |

End of guide. All project-specific answers are grounded in the repository reviewed on 15 December 2026. This guide does not add features or report new runtime measurements.
