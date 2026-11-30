# Eight-category BANKING77 experiment

## Research question and scope

Does a trained text classifier improve on a transparent keyword baseline for routing eight banking-support intents? This is a controlled subset experiment, not a financial-advice model or a claim about all 77 BANKING77 intents. Both methods receive only the description. Ticket titles, customer identities, teams, statuses and human corrections are excluded from this experiment's input.

| Category code | Initial team |
|---|---|
| card_arrival | Cards Support |
| card_not_working | Cards Support |
| pending_card_payment | Payments Support |
| declined_card_payment | Payments Support |
| pending_transfer | Transfers Support |
| cancel_transfer | Transfers Support |
| cash_withdrawal_charge | ATM Support |
| passcode_forgotten | Account Support |

## Data and leakage prevention

Source: [PolyAI BANKING77](https://github.com/PolyAI-LDN/task-specific-datasets/tree/57ec275d8078af65b7731c2a98be812d844a6d6b/banking_data), revision `57ec275d8078af65b7731c2a98be812d844a6d6b`. Attribution: Iñigo Casanueva et al., *Efficient Intent Detection with Dual Sentence Encoders*, 2020, [paper](https://arxiv.org/abs/2003.04807). The repository distributes the data under [CC BY 4.0](https://github.com/PolyAI-LDN/task-specific-datasets/blob/57ec275d8078af65b7731c2a98be812d844a6d6b/LICENSE).

`scripts/prepare_data.py` uses Python's standard CSV parser, including quoted commas/newlines. It verifies the two pinned source SHA256 hashes, requires the expected header, filters the eight classes, and checks blank messages. Audit keys casefold text and collapse whitespace; the original text remains unchanged as model input. All messages with conflicting labels are removed. Within a source, the first duplicate is kept. If a message occurs in both original sources, test takes precedence and the training copy is removed before splitting. The policy is stricter than byte-for-byte duplicate prevention. There are no normalized-message overlaps across the resulting three splits; an assertion enforces this.

Within each class, sort by SHA256 of `42:` plus normalized text, use the first rounded 20% for validation and the remainder for training. This avoids Python RNG/version-dependent shuffling. The original filtered test file is held out for final evaluation. Data auditing looks at message identity and labels only, never test performance. Text featurization and class mapping are fitted exclusively on the training split.

Observed audit: original source sizes 10,003 train / 3,080 test; selected 1,164 train / 320 test. One duplicate training example removed; no empty rows, conflicting labels, or train/test overlaps in this subset. Result: **930 train, 233 validation, 320 test**. The test set has 40 messages per category. Full per-category counts, file hashes, source revision and audit counts are in [dataset-manifest.json](../artifacts/reports/dataset-manifest.json). No synthetic examples enter research results. Manually categorized demo tickets are application fixtures only.

## Model, baseline and freeze

ML.NET 5.0.1 pipeline: `MapValueToKey(Label)` → `FeaturizeText(Description)` with defaults → multiclass `SdcaMaximumEntropy` with maximum 100 iterations, one training thread and seed 42 → predicted key converted back to string. Featurization and learned vocabulary live in the saved pipeline. Model metadata includes all settings, input definition, dataset manifest, SHA256/version, time, example count, and categories. Version identifies the actual model file, including preprocessing.

The independent ordered baseline checks phrases around passcodes, ATM charges, transfer cancellation/pending, declined/pending card payments, arrival and card failure. Full explicit rules are in `KeywordBaseline.cs`; unmatched inputs return `unclassified`. It is never used as API fallback or described as the trained model. Both initial methods were evaluated once on validation without a tuning search. Choices were recorded in [experiment-freeze.json](experiment-freeze.json) before reserved test evaluation. No model/rule changes were made after viewing test results. Re-running unchanged choices reproduces the experiment; future changes require a new documented experiment and should not treat this now-observed test set as unseen.

## Metrics and measured results

For each class, precision = TP/(TP+FP), recall = TP/(TP+FN), and F1 = 2PR/(P+R), with zero for undefined denominators. Macro-F1 is the unweighted mean of those eight class F1 values. Accuracy = total correct / all test examples, including unclassified baseline cases. This calculation does **not** use ML.NET `MacroAccuracy` as a proxy for macro-F1. The confusion matrix uses true labels as rows, predicted labels as columns, and includes an `unclassified` column.

| Method | Validation accuracy | Validation macro-F1 | Test accuracy | Test macro-F1 |
|---|---:|---:|---:|---:|
| Text + SDCA | 0.9356 | 0.9317 | 0.9719 | 0.9719 |
| Keyword rules | 0.6567 | 0.7611 | 0.6844 | 0.7856 |

Measured on native Arm64 macOS 26.7.1 / .NET runtime 10.0.15. ML test mean prediction latency **0.04694 ms**, median **0.0379 ms**, p95 **0.1044 ms**; baseline mean **0.000237 ms**, median **0.0002 ms**, p95 **0.0005 ms**. These are the recorded setup-verification run's measurements, subject to scheduler, JIT, GC and timer noise. Very short baseline calls approach timer resolution; do not infer precise speedup factors from this microbenchmark. Re-running training/evaluation rewrites timing reports with new measurements.

Method: load model and create engine before measurement, warm up each method on 30 examples, then one sequential pass over the same 320 held-out messages using `Stopwatch` around each prediction. No forced GC. Excludes model loading, HTTP, database, rendering and engine creation. Separate method passes in the same process. This measures warm single-engine inference latency, not end-to-end API latency or concurrent throughput. Training used the 930-example split only; final model was not refit on validation.

Artifacts in `artifacts/reports/`:

- `validation-{ml,baseline}.json` and `test-{ml,baseline}.json`: accuracy, macro-F1, per-class support/TP/FP/FN/precision/recall/F1, confusion matrix, latency, measured platform/time and model hash.
- `*-predictions.csv`: example SHA256, true label, predicted label for every evaluated example. Hashes join against prepared input without committing dataset messages.
- `dataset-manifest.json`: exact source/prepared hashes, revision, counts, policy and split settings.

Run `bash scripts/train.sh` to regenerate. Model ZIPs, raw/prepared messages and local databases are intentionally ignored. Reports are retained for review, distinct from the UI's demo-workload counters.

## Human feedback and limitations

The API records original prediction, score and model version. An agent/admin accepts or corrects the current category; history retains reviewer, time and original/current values. Corrections route to the configured team and remove ineligible assignments. Customers can ask for review again. Exported original/current labels and history support future curated offline retraining; feedback is not automatically incorporated. Future experiments need consent, deduplication, reviewer quality checks, and a fresh evaluation design before mixing real tickets into BANKING77 data.

SDCA always selects one of the trained classes. It has no verified unknown-intent detector. Unrelated text, misspellings, other languages, distribution shift and novel intents can produce confident wrong predictions. Model scores are not calibrated correctness probabilities. Every new ticket is marked for human review, and users can request another review. A missing/corrupt model or an unknown output label saves an unclassified ticket in the admin queue. This is a small balanced test subset with no uncertainty estimates, external validity study or production banking certification.
