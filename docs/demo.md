# Five-minute demonstration

Before starting: run `.\scripts\start.ps1`, open `http://127.0.0.1:4200`, and prepare separate browser profiles/private windows for customer, Cards agent and admin. All passwords: `DemoHelpdesk!2026`. Use fictional details.

| Time | Action / narration |
|---|---|
| 0:00–0:40 | Sign in as `customer@demo.local`. Show the overview and tickets marked **DEMO**. Explain this is simulated banking support; dashboard figures count application tickets, not experiment accuracy. |
| 0:40–1:25 | Create a ticket: **My card delivery is late**; description: **My new bank card has not arrived in the mail after three weeks. Where is my card delivery?** Open its detail, review team/status, and add a customer comment. The trained model uses description only. Category predictions remain subject to human review. |
| 1:25–2:30 | In another window sign in as `cards@demo.local`. Find the new ticket in the team queue. Claim it, accept its category, move **Open → In Progress**, and add **We are checking the delivery with the card team.** Then mark it **Resolved**. Show the history. |
| 2:30–3:05 | Refresh the customer's detail. Show the reply, resolved status, and history. Request a manual category review. Explain that status and review state are independent. |
| 3:05–3:55 | Sign in as `admin@demo.local`. Open the review queue; accept or correct the category. Show routing configuration and agent/team membership. Explain that changing category preserves the original prediction and reroutes the ticket. If demonstrating a mapping edit, restore the prior value afterward. Export CSV. |
| 3:55–4:35 | Open `artifacts/reports/test-ml.json` and `test-baseline.json`. Explain the 930/233/320 split, original held-out test source, 97.19% vs 68.44% accuracy, macro-F1 and confusion matrix. Explain that model score is not verified correctness probability and dashboard workload is unrelated to research metrics. |
| 4:35–5:00 | Show `STATUS.md`, test results and architecture. Explain eight-class limitations, human review, and future offline retraining. No correction changes the current model automatically. |

Optional missing-model demonstration: stop the normal application, then run the API in one PowerShell terminal:

```powershell
$env:Paths__Model = Join-Path $env:TEMP 'no-helpdesk-model.zip'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
.\scripts\dotnet.ps1 run --project src/SmartHelpdesk.Api --no-launch-profile --urls http://127.0.0.1:5080
```

In a second terminal, run `npm.cmd start` from `src/smart-helpdesk-ui`. Create a customer ticket: it still saves, displays pending manual review, and appears in the admin review queue. After stopping both processes, run `Remove-Item Env:Paths__Model -ErrorAction SilentlyContinue` in the API terminal and use `start.ps1` for normal operation. This does not delete the trained model.
