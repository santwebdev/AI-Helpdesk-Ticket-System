import { ChangeDetectorRef, Component, OnInit, inject } from "@angular/core";
import { Api, Catalog, message } from "./api";
import { SHARED } from "./shared";

@Component({
  standalone: true,
  imports: SHARED,
  template: `
    <div class="page-heading">
      <div>
        <span class="eyebrow">ADMINISTRATION</span>
        <h1>Configuration<span class="heading-dot">.</span></h1>
        <p class="muted">Connect each request with the right team.</p>
      </div>
    </div>
    @if (error) {
      <div class="error" role="alert">{{ error }}</div>
    }
    @if (notice) {
      <div class="success" role="status">{{ notice }}</div>
    }
    @if (loading) {
      <mat-progress-bar mode="indeterminate" />
    }
    <section class="panel settings-panel">
      <div class="panel-heading">
        <div>
          <h3>Category routing</h3>
          <p>
            Updating a mapping also reroutes existing tickets and clears
            ineligible agent assignments.
          </p>
        </div>
        <span class="subtle-tag">8 SUPPORTED CATEGORIES</span>
      </div>
      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Category</th>
              <th>Assigned team</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            @for (c of catalog?.categories; track c.id) {
              <tr>
                <td>
                  <strong>{{ c.displayName }}</strong
                  ><span class="ticket-meta">{{ c.code }}</span>
                </td>
                <td>
                  <mat-form-field appearance="outline" subscriptSizing="dynamic"
                    ><mat-label>Team for {{ c.displayName }}</mat-label
                    ><mat-select [(ngModel)]="c.assignedTeamId">
                      @for (t of catalog?.teams; track t.id) {
                        <mat-option [value]="t.id">{{ t.name }}</mat-option>
                      }
                    </mat-select></mat-form-field
                  >
                </td>
                <td>
                  <button
                    mat-stroked-button
                    [disabled]="busy"
                    (click)="saveCategory(c.id, c.assignedTeamId)"
                  >
                    Save mapping
                  </button>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    </section>
    <section class="panel settings-panel">
      <div class="panel-heading">
        <div>
          <h3>Agent membership</h3>
          <p>
            An agent sees tickets for their current team. Moving an agent
            releases incompatible assignments.
          </p>
        </div>
      </div>
      <div class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Agent</th>
              <th>Team</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            @for (a of agents; track a.id) {
              <tr>
                <td>{{ a.email }}</td>
                <td>
                  <mat-form-field appearance="outline" subscriptSizing="dynamic"
                    ><mat-label>Team for {{ a.email }}</mat-label
                    ><mat-select [(ngModel)]="a.teamId">
                      @for (t of catalog?.teams; track t.id) {
                        <mat-option [value]="t.id">{{ t.name }}</mat-option>
                      }
                    </mat-select></mat-form-field
                  >
                </td>
                <td>
                  <button
                    mat-stroked-button
                    [disabled]="busy"
                    (click)="saveAgent(a.id, a.teamId)"
                  >
                    Save membership
                  </button>
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    </section>
    <section class="panel form-panel">
      <h3>Create a support team</h3>
      <form #form="ngForm" class="inline-form" (ngSubmit)="createTeam()">
        <mat-form-field appearance="outline"
          ><mat-label>Team name</mat-label
          ><input
            matInput
            name="teamName"
            [(ngModel)]="teamName"
            required
            minlength="2"
            maxlength="100" /></mat-form-field
        ><button mat-flat-button [disabled]="busy || form.invalid">
          Create team
        </button>
      </form>
    </section>
  `,
})
export class SettingsComponent implements OnInit {
  api = inject(Api);
  cdr = inject(ChangeDetectorRef);
  catalog: Catalog | null = null;
  agents: { id: string; email: string; teamId: number }[] = [];
  loading = true;
  busy = false;
  error = "";
  notice = "";
  teamName = "";
  async ngOnInit() {
    await this.load();
  }
  async load() {
    try {
      [this.catalog, this.agents] = await Promise.all([
        this.api.get<Catalog>("/catalog"),
        this.api.get<{ id: string; email: string; teamId: number }[]>(
          "/admin/agents",
        ),
      ]);
    } catch (e) {
      this.error = message(e);
    } finally {
      this.loading = false;
      this.cdr.markForCheck();
    }
  }
  async saveCategory(id: number, teamId: number) {
    await this.save(() =>
      this.api.put("/admin/categories/" + id + "/team", { teamId }),
    );
  }
  async saveAgent(id: string, teamId: number) {
    await this.save(() =>
      this.api.put("/admin/agents/" + id + "/team", { teamId }),
    );
  }
  async createTeam() {
    await this.save(() =>
      this.api.post("/admin/teams", { name: this.teamName }),
    );
    if (!this.error) this.teamName = "";
    this.cdr.markForCheck();
  }
  async save(fn: () => Promise<unknown>) {
    this.busy = true;
    this.error = "";
    this.notice = "";
    try {
      await fn();
      await this.load();
      this.notice = "Configuration saved.";
    } catch (e) {
      this.error = message(e);
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }
}
