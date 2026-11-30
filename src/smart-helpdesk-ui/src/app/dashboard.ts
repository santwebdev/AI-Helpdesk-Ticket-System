import { ChangeDetectorRef, Component, OnInit, inject } from "@angular/core";
import {
  Api,
  Dashboard,
  Ticket,
  TicketPage,
  message,
  statusLabel,
} from "./api";
import { SHARED } from "./shared";

@Component({
  standalone: true,
  imports: SHARED,
  template: `
    <div class="page-heading">
      <div>
        <span class="eyebrow">YOUR WORKSPACE, AT A GLANCE</span>
        <h1>Overview<span class="heading-dot">.</span></h1>
        <p class="muted">
          {{
            api.customer
              ? "A clear view of your support requests."
              : "Keep the queue moving and every request in view."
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
    @if (loading) {
      <mat-progress-bar mode="indeterminate" />
    }
    @if (data; as d) {
      <section class="welcome-banner">
        <div>
          <span class="eyebrow light-text"
            >A MORE CONNECTED SUPPORT EXPERIENCE</span
          >
          <h2>
            {{
              api.customer
                ? "A question today. A step forward tomorrow."
                : "Every request deserves the right attention."
            }}
          </h2>
          <p>
            {{
              api.customer
                ? "Tell us what happened. Your support team will take it from there."
                : "Review, route, and resolve with a clear record of every step."
            }}
          </p>
          <a routerLink="/tickets"
            >{{
              api.customer ? "View your requests" : "Open your ticket queue"
            }}
            <span>↗</span></a
          >
        </div>
        <div class="banner-graphic" aria-hidden="true">
          <span>✓</span><i></i><b>SUPPORT, CONNECTED</b>
        </div>
      </section>
      <section class="stat-grid">
        <article class="stat-card">
          <div class="stat-label">Total tickets <span>▤</span></div>
          <strong>{{ d.total }}</strong
          ><small>Within your workspace</small>
        </article>
        <article class="stat-card">
          <div class="stat-label">
            Active requests <span class="orange">◷</span>
          </div>
          <strong>{{ d.active }}</strong
          ><small>Open or in progress</small>
        </article>
        <article class="stat-card">
          <div class="stat-label">
            {{ api.customer ? "Awaiting review" : "Category reviews" }}
            <span class="blue">◎</span>
          </div>
          <strong>{{ d.needsReview }}</strong
          ><small>Waiting for a human review</small>
        </article>
        <article class="stat-card">
          <div class="stat-label">
            Resolved & closed <span class="green">✓</span>
          </div>
          <strong>{{ d.resolved }}</strong
          ><small>Requests taken care of</small>
        </article>
      </section>
      <div class="dashboard-columns">
        <section class="panel">
          <div class="panel-heading">
            <div>
              <h3>Request activity</h3>
              <p>Current status of visible tickets</p>
            </div>
            <span class="subtle-tag">LIVE WORKSPACE</span>
          </div>
          <div class="bar-chart">
            @for (s of d.byStatus; track s.label) {
              <div class="bar-column">
                <span>{{ s.count }}</span>
                <div class="bar-track">
                  <div
                    class="bar"
                    [style.height.%]="d.total ? (100 * s.count) / d.total : 0"
                    [class]="'bar bar-' + s.label"
                  ></div>
                </div>
                <small>{{ label(s.label) }}</small>
              </div>
            }
          </div>
        </section>
        <section class="panel category-panel">
          <div class="panel-heading">
            <div>
              <h3>By category</h3>
              <p>Where requests need support</p>
            </div>
          </div>
          @for (c of d.byCategory; track c.label) {
            <div class="category-row">
              <div>
                <span>{{ c.label }}</span
                ><strong>{{ c.count }}</strong>
              </div>
              <div class="category-track">
                <i
                  [style.width.%]="d.total ? (100 * c.count) / d.total : 0"
                ></i>
              </div>
            </div>
          } @empty {
            <p class="empty-text">Categories appear as tickets arrive.</p>
          }
        </section>
      </div>
      <section class="panel recent-panel">
        <div class="panel-heading">
          <div>
            <h3>Recent tickets</h3>
            <p>The latest in your workspace</p>
          </div>
          <a routerLink="/tickets" class="text-link">View all tickets ↗</a>
        </div>
        <div class="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Ticket</th>
                <th>Category</th>
                <th>Status</th>
                <th>Last updated</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (t of recent; track t.id) {
                <tr>
                  <td>
                    <a [routerLink]="['/tickets', t.id]" class="ticket-title">{{
                      t.title
                    }}</a
                    ><span class="ticket-meta"
                      >{{ t.ticketNumber }}
                      @if (t.isDemo) {
                        <span class="demo-tag">DEMO</span>
                      }
                    </span>
                  </td>
                  <td>{{ t.category || "Pending review" }}</td>
                  <td>
                    <span class="status" [class]="'status ' + t.status">{{
                      label(t.status)
                    }}</span>
                  </td>
                  <td class="muted">
                    {{ t.updatedAtUtc | date: "d MMM, HH:mm" }}
                  </td>
                  <td>
                    <a
                      [routerLink]="['/tickets', t.id]"
                      aria-label="Open ticket"
                      class="row-arrow"
                      >↗</a
                    >
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="5" class="empty-text">
                    No tickets yet. Your requests will appear here.
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>
      <div class="data-note">
        <span>ⓘ</span>
        <p>
          These counts include {{ d.demonstrationTickets }} labeled demo
          tickets.
          @if (api.staff) {
            Ticket figures are separate from the BANKING77 experiment results.
          }
        </p>
      </div>
    }
  `,
})
export class DashboardComponent implements OnInit {
  api = inject(Api);
  cdr = inject(ChangeDetectorRef);
  data: Dashboard | null = null;
  recent: Ticket[] = [];
  loading = true;
  error = "";
  label = statusLabel;
  async ngOnInit() {
    try {
      const [d, t] = await Promise.all([
        this.api.get<Dashboard>("/reports/dashboard"),
        this.api.get<TicketPage>("/tickets", { pageSize: 5 }),
      ]);
      this.data = d;
      this.recent = t.items;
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
