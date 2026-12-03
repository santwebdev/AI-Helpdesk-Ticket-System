# Windows setup conversion — 3 December 2026

Setup now targets Windows 11 x64 with native PowerShell scripts. Bash setup scripts were removed. See [Windows instructions](README.md) and [environment](docs/environment.md). A Windows CI workflow covers setup, build, training, migration checks, backend tests and browser tests. It has not been run from this session; Windows execution remains unverified.

Local conversion checks passed: all seven scripts parsed with PowerShell 7.4.13; non-Windows rejection, native failure handling, argument forwarding with spaces and local SDK path selection were exercised. Workflow YAML parsed successfully. These are setup checks on the development host, not Windows runtime verification.

The following is the historical implementation report. Its measurements and passed checks predate this conversion.

# Delivery status — 22 November 2026

Implemented and verified locally on **macOS 26.7.1, native Apple Silicon Arm64**. This was not remote Linux execution. [Environment details](docs/environment.md).

## Completed

- .NET 10 API with controllers, services, validated DTOs, EF Core SQLite and a committed initial migration; ASP.NET Core Identity, three roles, cookie login/logout/current-user endpoints, CSRF protection, lockout and login rate limiting.
- Server-enforced customer ownership, current agent team visibility, exclusive claim-before-edit permissions, admin configuration, forward-only ticket statuses and optimistic concurrency conflicts.
- Creation and saved-model routing; unclassified/missing-model fallback; human category acceptance/correction retaining the original prediction, routing, assignment cleanup, comments and audit history; customer review requests.
- Angular 21 + Material login, dashboard, customer list/create/detail, agent team queue, admin review/configuration, filters, pagination, empty/loading/error states, charts and visibility-scoped CSV export.
- Idempotent development-only users/roles/teams/categories and eight clearly labeled manually categorized demo fixtures.
- ML.NET description-only text featurization + SDCA maximum entropy classifier, shared contracts, separate trainer and API saved-model loading. Serialized thread-safe inference with model hash/version checks.
- Revision/hash-pinned BANKING77 preparation, quoted CSV parsing, empty/duplicate/conflict audits, deterministic stratified train/validation split and untouched original-source test split. No synthetic research data.
- Frozen independent keyword baseline, measured validation/final evaluation, macro-F1 from per-class precision/recall, confusion matrices, per-example prediction CSVs, and documented warm-inference latency measurements.
- Locked dependencies, README, Mermaid architecture/database diagrams, methodology and five-minute demo. The earlier setup scripts have been replaced by Windows PowerShell scripts.

## Verification

| Check | Result |
|---|---|
| SDK architecture and download checksum | Native osx-arm64 SDK 10.0.404, SHA512 verified |
| Early training/save smoke test | Passed on 96 real training examples, before implementing most application features |
| Fresh-process reload/prediction | Passed; real saved ML.NET pipeline, not a keyword substitute |
| Full training and validation | Passed; 930 training / 233 validation examples |
| Dataset preparation repeated | Same SHA256 values and split counts; one duplicate removed; split overlap assertion passes |
| Reserved final evaluation | Passed on 320 examples; outputs in `artifacts/reports/` |
| Backend build | Passed with zero warnings/errors |
| Meaningful xUnit integration tests | 12 passed, 0 failed; real Identity cookies + antiforgery, isolated SQLite databases |
| Migration consistency | No pending model changes |
| Database startup/migration/seeding | Passed; repeated startup did not duplicate fixtures |
| Angular production build | Passed |
| Chrome end-to-end tests | 3 passed: customer→agent→customer workflow; admin configuration/mobile overview; failed login/empty queue/logout/session renewal |
| Desktop/mobile visual inspection | Passed; previews in `artifacts/preview-desktop.png` and `artifacts/preview-mobile.png` |
| Documented setup command | Passed end to end: locked restores, smoke/full training, fresh-process prediction, evaluation, migration, tests and Angular build |
| Research report consistency | CSV row counts, overall accuracy, macro-F1 and confusion-matrix totals independently recomputed and matched |

Test coverage includes customer ownership of detail/comment/review; foreign-team access and claim rejection; claim exclusivity; assigned-agent restrictions; configured routing; category correction retaining original prediction and clearing incompatible assignment; comment/correction/status/review history; all valid transitions and rejected skips/backtracking; actual missing-model behavior; unknown-label/prediction-unavailable fallback; dashboard/export/admin restrictions; CSRF rejection; CSV formula/quote handling; agent membership/mapping changes and immediate visibility changes.

Measured test results: ML **97.19% accuracy, 0.9719 macro-F1**; baseline **68.44% accuracy, 0.7856 macro-F1**. These describe the eight-category BANKING77 experiment only. Ticket-dashboard figures include labeled development fixtures and separate browser-test tickets.

## Limitations and verification boundary

- The eight-class model has no verified unknown-intent detector; unrelated messages may be misclassified. Prediction scores are not calibrated correctness probabilities. Human review remains necessary.
- Corrections are persisted for future curated offline retraining, not immediate online learning. Restart the API after replacing a trained model.
- Native Arm64 Mac, installed Node 20.19.5/npm 10.8.2, local Chrome, HTTP development proxy and local SQLite were tested. Intel Macs, Linux/Windows, Node 24, published/HTTPS hosting and high concurrent load have not been exercised. Node 24 LTS is recommended for a fresh supported runtime installation; no global tools were upgraded.
- The UI has no self-registration/password-reset email flow; Identity handles password hashing, lockout and password-management APIs. Demo accounts are development only. No external email, payments or cloud deployment are included.
- Local SQLite and serialized inference favor clarity for a college project. This is not a production banking deployment; no claim of production certification or broad-language/general-domain accuracy is made.
- Some NuGet downloads timed out during setup and passed on retry. Sandboxed first compilation stalled; successful builds, ML runs and browser checks used approved execution outside the sandbox on this same Mac.
- npm audit initially reported high/critical development-tool advisories. Updating local Angular CLI/build to **21.2.30** resolved those. **16 moderate findings remain in the CLI's transitive glob/minimatch dependency chain**; production dependencies have no reported findings. Audit reports are retained under `artifacts/verification/`. Recheck supported upstream patches before using tooling on untrusted projects; the local server binds to 127.0.0.1.

No required application features remain scaffolded. Optional future work: new-intent detection with a separately designed evaluation set, curated feedback retraining, account provisioning UX, and production hosting/load validation.
