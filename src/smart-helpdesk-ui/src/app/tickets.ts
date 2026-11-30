import { ChangeDetectorRef, Component, OnInit, inject } from "@angular/core";
import { ActivatedRoute, Router } from "@angular/router";
import { Api, Catalog, Ticket, TicketPage, message, statusLabel } from "./api";
import { SHARED } from "./shared";

@Component({
  standalone: true,
  imports: SHARED,
  template: `
    <div class="page-heading">
      <div>
        <span class="eyebrow">{{
          review ? "HUMAN FEEDBACK" : "REQUEST MANAGEMENT"
        }}</span>
        <h1>
          {{
            review
              ? "Review queue"
              : api.agent
                ? "Team queue"
                : api.admin
                  ? "All tickets"
                  : "My tickets"
          }}<span class="heading-dot">.</span>
        </h1>
        <p class="muted">
          {{
            review
              ? "Review predicted categories and route unclassified requests."
              : "Every request, with its next step in view."
          }}
        </p>
      </div>
      <div class="heading-actions">
        <button mat-stroked-button (click)="download()">↓ Export CSV</button>
        @if (api.customer) {
          <a mat-flat-button routerLink="/new">＋ Create ticket</a>
        }
      </div>
    </div>
    @if (error) {
      <div class="error" role="alert">{{ error }}</div>
    }
    <section class="panel">
      <form class="filter-bar" (ngSubmit)="page = 0; load()">
        <mat-form-field appearance="outline" class="search-field"
          ><mat-label>Search title or ticket number</mat-label
          ><input
            matInput
            [(ngModel)]="search"
            name="search"
            maxlength="160" /></mat-form-field
        ><mat-form-field appearance="outline"
          ><mat-label>Status</mat-label
          ><mat-select
            [(ngModel)]="status"
            name="status"
            (selectionChange)="page = 0; load()"
            ><mat-option value="">All statuses</mat-option>
            @for (s of statuses; track s) {
              <mat-option [value]="s">{{ label(s) }}</mat-option>
            }
          </mat-select></mat-form-field
        ><mat-form-field appearance="outline"
          ><mat-label>Category</mat-label
          ><mat-select
            [(ngModel)]="categoryId"
            name="category"
            (selectionChange)="page = 0; load()"
            ><mat-option [value]="0">All categories</mat-option>
            @for (c of catalog?.categories; track c.id) {
              <mat-option [value]="c.id">{{ c.displayName }}</mat-option>
            }
          </mat-select></mat-form-field
        ><button mat-stroked-button type="submit">Search</button>
      </form>
      @if (loading) {
        <mat-progress-bar mode="indeterminate" />
      }
      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Ticket / subject</th>
              <th>Category & team</th>
              <th>Status</th>
              <th>Review</th>
              <th>Updated</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            @for (t of data?.items; track t.id) {
              <tr>
                <td>
                  <a class="ticket-title" [routerLink]="['/tickets', t.id]">{{
                    t.title
                  }}</a
                  ><span class="ticket-meta"
                    >{{ t.ticketNumber }}
                    @if (t.isDemo) {
                      <span class="demo-tag">DEMO</span>
                    }
                  </span>
                </td>
                <td>
                  {{ t.category || "Pending classification"
                  }}<span class="ticket-meta">{{
                    t.team || "Awaiting routing"
                  }}</span>
                </td>
                <td>
                  <span [class]="'status ' + t.status">{{
                    label(t.status)
                  }}</span>
                </td>
                <td>
                  <span [class]="t.needsReview ? 'review-label' : 'muted'">{{
                    t.needsReview ? "Needs review" : "Reviewed"
                  }}</span>
                </td>
                <td class="muted nowrap">
                  {{ t.updatedAtUtc | date: "d MMM, HH:mm" }}
                </td>
                <td>
                  <a
                    [routerLink]="['/tickets', t.id]"
                    class="row-arrow"
                    aria-label="View ticket"
                    >↗</a
                  >
                </td>
              </tr>
            } @empty {
              <tr>
                <td colspan="6" class="empty-state">
                  <span>▤</span>
                  <h3>
                    {{ loading ? "Loading tickets…" : "No tickets to show" }}
                  </h3>
                  <p>
                    {{
                      review
                        ? "Requests needing a category review will appear here."
                        : "Try another filter or create your first support request."
                    }}
                  </p>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
      <mat-paginator
        [length]="data?.total || 0"
        [pageIndex]="page"
        [pageSize]="10"
        [hidePageSize]="true"
        (page)="page = $event.pageIndex; load()"
        aria-label="Ticket pages"
      />
    </section>
  `,
})
export class TicketsComponent implements OnInit {
  api = inject(Api);
  cdr = inject(ChangeDetectorRef);
  route = inject(ActivatedRoute);
  review = false;
  loading = true;
  error = "";
  data: TicketPage | null = null;
  catalog: Catalog | null = null;
  search = "";
  status = "";
  categoryId = 0;
  page = 0;
  label = statusLabel;
  statuses = ["Open", "InProgress", "Resolved", "Closed"];
  async ngOnInit() {
    this.review = !!this.route.snapshot.data["review"];
    try {
      this.catalog = await this.api.get<Catalog>("/catalog");
    } catch (e) {
      this.error = message(e);
    }
    await this.load();
  }
  async load() {
    this.loading = true;
    this.error = "";
    const p: Record<string, string | number | boolean> = {
      page: this.page + 1,
      pageSize: 10,
    };
    if (this.search) p["search"] = this.search;
    if (this.status) p["status"] = this.status;
    if (this.categoryId) p["categoryId"] = this.categoryId;
    if (this.review) p["needsReview"] = true;
    try {
      this.data = await this.api.get<TicketPage>("/tickets", p);
    } catch (e) {
      this.error = message(e);
    } finally {
      this.loading = false;
      this.cdr.markForCheck();
    }
  }
  async download() {
    try {
      await this.api.export();
    } catch (e) {
      this.error = message(e);
    }
  }
}

@Component({
  standalone: true,
  imports: SHARED,
  template: `
    <a routerLink="/tickets" class="back-link">← Back to my tickets</a>
    <div class="page-heading">
      <div>
        <span class="eyebrow">WE’RE HERE TO HELP</span>
        <h1>Create a ticket<span class="heading-dot">.</span></h1>
        <p class="muted">
          Tell us what happened. We’ll help you find the next step.
        </p>
      </div>
    </div>
    <div class="create-grid">
      <section class="panel form-panel">
        @if (error) {
          <div class="error" role="alert">{{ error }}</div>
        }
        <form #form="ngForm" (ngSubmit)="submit()">
          <h3>Your request</h3>
          <p class="muted">
            A few details help the team understand your concern.
          </p>
          <mat-form-field appearance="outline"
            ><mat-label>Subject</mat-label
            ><input
              matInput
              name="title"
              [(ngModel)]="title"
              required
              minlength="3"
              maxlength="160"
              placeholder="A short summary of your concern"
            /><mat-hint align="end"
              >{{ title.length }} / 160</mat-hint
            ></mat-form-field
          ><mat-form-field appearance="outline"
            ><mat-label>What can we help you with?</mat-label
            ><textarea
              matInput
              name="description"
              [(ngModel)]="description"
              required
              minlength="10"
              maxlength="6000"
              rows="8"
              placeholder="Describe the issue and when it started."
            ></textarea
            ><mat-hint
              >At least 10 characters. Avoid account numbers and
              passwords.</mat-hint
            ></mat-form-field
          >
          <div class="form-actions">
            <a mat-button routerLink="/tickets">Cancel</a
            ><button
              mat-flat-button
              [disabled]="
                busy ||
                form.invalid ||
                title.trim().length < 3 ||
                description.trim().length < 10
              "
            >
              {{ busy ? "Sending…" : "Submit request →" }}
            </button>
          </div>
        </form>
      </section>
      <aside class="help-card">
        <span class="help-symbol">↗</span>
        <h3>A clear request helps us help you.</h3>
        <p>
          Include what you were trying to do, what happened, and how long you’ve
          been waiting.
        </p>
        <hr />
        <span class="small-label">WHAT HAPPENS NEXT</span>
        <ol>
          <li>We receive your request.</li>
          <li>It goes to a support team.</li>
          <li>You can follow updates here.</li>
        </ol>
        <p class="small">
          This is a college demonstration. Please use fictional details.
        </p>
      </aside>
    </div>
  `,
})
export class NewTicketComponent {
  api = inject(Api);
  cdr = inject(ChangeDetectorRef);
  router = inject(Router);
  title = "";
  description = "";
  busy = false;
  error = "";
  async submit() {
    this.busy = true;
    this.error = "";
    try {
      const t = await this.api.post<Ticket>("/tickets", {
        title: this.title,
        description: this.description,
      });
      await this.router.navigate(["/tickets", t.id]);
    } catch (e) {
      this.error = message(e);
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }
}

@Component({
  standalone: true,
  imports: SHARED,
  template: `
    <a routerLink="/tickets" class="back-link">← Back to tickets</a>
    @if (loading) {
      <mat-progress-bar mode="indeterminate" />
    }
    @if (error) {
      <div class="error" role="alert">{{ error }}</div>
    }
    @if (notice) {
      <div class="success" role="status">{{ notice }}</div>
    }
    @if (ticket; as t) {
      <div class="page-heading detail-heading">
        <div>
          <span class="eyebrow"
            >{{ t.ticketNumber }}
            @if (t.isDemo) {
              <span class="demo-tag">DEMONSTRATION FIXTURE</span>
            }
          </span>
          <h1>{{ t.title }}</h1>
          <div class="detail-meta">
            <span [class]="'status ' + t.status">{{ label(t.status) }}</span
            ><span>Created {{ t.createdAtUtc | date: "d MMM y, HH:mm" }}</span>
          </div>
        </div>
        @if (api.agent && !t.assignedAgentId && t.status !== "Closed") {
          <button
            mat-flat-button
            [disabled]="busy"
            (click)="action('claim', {})"
          >
            Claim ticket
          </button>
        }
      </div>
      <div class="detail-grid">
        <div>
          <section class="panel description-panel">
            <h3>Request details</h3>
            <p class="preserve">{{ t.description }}</p>
          </section>
          <section class="panel comments-panel">
            <div class="panel-heading">
              <h3>Conversation</h3>
              <span class="count-tag">{{ t.comments.length }}</span>
            </div>
            @for (c of t.comments; track c.id) {
              <article class="comment">
                <div class="comment-meta">
                  <strong>{{ c.author }}</strong
                  ><time>{{ c.createdAtUtc | date: "d MMM, HH:mm" }}</time>
                </div>
                <p class="preserve">{{ c.message }}</p>
              </article>
            } @empty {
              <p class="empty-text">
                No comments yet. Updates from your support team will appear
                here.
              </p>
            }
            @if (t.status !== "Closed" && (!api.agent || canHandle)) {
              <form
                #commentForm="ngForm"
                (ngSubmit)="sendComment()"
                class="comment-form"
              >
                <mat-form-field appearance="outline"
                  ><mat-label>Add a comment</mat-label
                  ><textarea
                    matInput
                    [(ngModel)]="comment"
                    name="comment"
                    rows="3"
                    required
                    maxlength="4000"
                  ></textarea></mat-form-field
                ><button mat-flat-button [disabled]="busy || !comment.trim()">
                  Send comment →
                </button>
              </form>
            } @else if (api.agent && !canHandle) {
              <p class="small muted">
                Claim this ticket to add comments and make changes.
              </p>
            }
          </section>
          <section class="panel history-panel">
            <h3>Ticket history</h3>
            <div class="timeline">
              @for (h of t.history; track h.id) {
                <div class="timeline-item">
                  <i></i>
                  <div>
                    <strong>{{ eventLabel(h.eventType) }}</strong>
                    @if (h.oldValue || h.newValue) {
                      <p>
                        {{ h.oldValue }}
                        {{ h.oldValue && h.newValue ? "→" : "" }}
                        {{ h.newValue }}
                      </p>
                    }
                    <small
                      >{{ h.by }} ·
                      {{ h.createdAtUtc | date: "d MMM, HH:mm" }}</small
                    >
                  </div>
                </div>
              }
            </div>
          </section>
        </div>
        <aside>
          <section class="panel ticket-properties">
            <h3>Ticket overview</h3>
            <dl>
              <dt>Category</dt>
              <dd>{{ t.category || "Pending manual review" }}</dd>
              <dt>Support team</dt>
              <dd>{{ t.team || "Awaiting routing" }}</dd>
              <dt>Assigned agent</dt>
              <dd>{{ t.assignedAgent || "Unassigned" }}</dd>
              <dt>Category review</dt>
              <dd>
                <span
                  [class]="t.needsReview ? 'review-label' : 'reviewed-label'"
                  >{{ t.needsReview ? "Needs review" : "Reviewed" }}</span
                >
              </dd>
              <dt>Last updated</dt>
              <dd>{{ t.updatedAtUtc | date: "d MMM y, HH:mm" }}</dd>
            </dl>
            @if (api.customer) {
              <button
                mat-stroked-button
                class="wide"
                [disabled]="busy"
                (click)="action('request-review', {})"
              >
                Request category review
              </button>
            }
          </section>
          @if (api.staff) {
            <section class="panel review-panel">
              <span class="small-label">HUMAN FEEDBACK</span>
              <h3>Review classification</h3>
              <p class="small muted">
                Original prediction:
                <strong>{{
                  t.predictedCategory || "Unavailable / demo fixture"
                }}</strong>
              </p>
              @if (t.predictionScore !== null) {
                <p class="small muted">
                  Model score: {{ t.predictionScore | number: "1.3-3" }}
                  <br />This score is not a verified probability.
                </p>
              }
              @if (canHandle) {
                <mat-form-field appearance="outline"
                  ><mat-label>Confirmed category</mat-label
                  ><mat-select [(ngModel)]="categoryId" name="reviewCategory">
                    @for (c of catalog?.categories; track c.id) {
                      <mat-option [value]="c.id">{{
                        c.displayName
                      }}</mat-option>
                    }
                  </mat-select></mat-form-field
                ><button
                  mat-flat-button
                  class="wide"
                  [disabled]="busy || !categoryId"
                  (click)="
                    action('category-review', { categoryId: categoryId })
                  "
                >
                  {{
                    categoryId === t.currentCategoryId
                      ? "Accept category"
                      : "Correct & route"
                  }}
                </button>
                <p class="small muted">
                  Corrections are saved for future offline retraining.
                </p>
              } @else {
                <p class="small muted">
                  Claim this team ticket to review its category.
                </p>
              }
            </section>
            @if (canHandle && t.status !== "Closed") {
              <section class="panel status-panel">
                <h3>Next step</h3>
                <p class="small muted">
                  Update the request as work progresses.
                </p>
                <button
                  mat-flat-button
                  class="wide"
                  [disabled]="busy"
                  (click)="changeStatus()"
                >
                  {{ nextStatusText }}
                </button>
              </section>
            }
          }
        </aside>
      </div>
    }
  `,
})
export class TicketDetailComponent implements OnInit {
  api = inject(Api);
  cdr = inject(ChangeDetectorRef);
  route = inject(ActivatedRoute);
  router = inject(Router);
  ticket: Ticket | null = null;
  catalog: Catalog | null = null;
  loading = true;
  busy = false;
  error = "";
  notice = "";
  comment = "";
  categoryId = 0;
  label = statusLabel;
  get canHandle() {
    return (
      this.api.admin ||
      (!!this.ticket &&
        this.api.agent &&
        this.ticket.assignedAgentId === this.api.user()?.id)
    );
  }
  get nextStatus() {
    const states = ["Open", "InProgress", "Resolved", "Closed"];
    return states[states.indexOf(this.ticket?.status || "Open") + 1];
  }
  get nextStatusText() {
    return this.nextStatus === "InProgress"
      ? "Start working →"
      : this.nextStatus === "Resolved"
        ? "Mark resolved ✓"
        : "Close ticket ✓";
  }
  async ngOnInit() {
    try {
      this.catalog = await this.api.get<Catalog>("/catalog");
      await this.load();
    } catch (e) {
      this.error = message(e);
    } finally {
      this.loading = false;
      this.cdr.markForCheck();
    }
  }
  async load() {
    this.ticket = await this.api.get<Ticket>(
      "/tickets/" + this.route.snapshot.paramMap.get("id"),
    );
    this.categoryId = this.ticket.currentCategoryId || 0;
    this.cdr.markForCheck();
  }
  async action(path: string, body: unknown) {
    this.busy = true;
    this.error = "";
    this.notice = "";
    try {
      const routedTeam =
        path === "category-review"
          ? this.catalog?.categories.find((c) => c.id === this.categoryId)
              ?.assignedTeamId
          : null;
      await this.api.post("/tickets/" + this.ticket!.id + "/" + path, body);
      this.notice = "Your update has been saved.";
      if (
        this.api.agent &&
        routedTeam &&
        routedTeam !== this.api.user()?.teamId
      ) {
        await this.router.navigateByUrl("/tickets");
        return;
      }
      await this.load();
    } catch (e) {
      this.error = message(e);
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }
  async sendComment() {
    await this.action("comments", { message: this.comment });
    if (!this.error) this.comment = "";
    this.cdr.markForCheck();
  }
  async changeStatus() {
    this.busy = true;
    this.error = "";
    this.notice = "";
    try {
      await this.api.patch("/tickets/" + this.ticket!.id + "/status", {
        status: this.nextStatus,
      });
      await this.load();
      this.notice = "Ticket status updated.";
    } catch (e) {
      this.error = message(e);
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }
  eventLabel(type: string) {
    return type.replace(/([a-z])([A-Z])/g, "$1 $2");
  }
}
