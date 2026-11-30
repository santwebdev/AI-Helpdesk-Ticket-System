import { Component, inject } from "@angular/core";
import {
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from "@angular/router";
import { Api, message } from "./api";
import { MatButtonModule } from "@angular/material/button";

@Component({
  selector: "app-root",
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatButtonModule],
  template: `
    @if (api.user()) {
      <div class="app-shell">
        <aside class="sidebar">
          <a class="brand" routerLink="/dashboard"
            ><span class="brand-mark">r<span>·</span></span
            ><span
              >resolve<span class="brand-sub">SMART HELPDESK</span></span
            ></a
          >
          <div class="workspace-label">WORKSPACE</div>
          <nav aria-label="Main navigation">
            <a routerLink="/dashboard" routerLinkActive="active"
              ><span class="nav-icon">◫</span>Overview</a
            >
            <a routerLink="/tickets" routerLinkActive="active"
              ><span class="nav-icon">▤</span
              >{{
                api.agent
                  ? "Team queue"
                  : api.admin
                    ? "All tickets"
                    : "My tickets"
              }}</a
            >
            @if (api.customer) {
              <a routerLink="/new" routerLinkActive="active"
                ><span class="nav-icon">＋</span>Create a ticket</a
              >
            }
            @if (api.admin) {
              <a routerLink="/review" routerLinkActive="active"
                ><span class="nav-icon">◎</span>Review queue</a
              ><a routerLink="/settings" routerLinkActive="active"
                ><span class="nav-icon">⚙</span>Configuration</a
              >
            }
          </nav>
          <div class="sidebar-bottom">
            <div class="local-tag"><i></i>Local workspace</div>
            <p>Banking support, made simpler.</p>
            <span class="small">M.Tech project · 2026</span>
          </div>
        </aside>
        <div class="workspace">
          <header class="topbar">
            <span class="breadcrumb"
              >Workspace <span>/</span>
              {{ api.user()?.roles?.[0] }} portal</span
            >
            <div class="topbar-right">
              <span class="environment">DEMONSTRATION</span>
              <div class="avatar">
                {{ api.user()?.email?.slice(0, 1)?.toUpperCase() }}
              </div>
              <span class="user-email">{{ api.user()?.email }}</span
              ><button mat-button (click)="logout()">Sign out</button>
            </div>
          </header>
          @if (error) {
            <div class="error" role="alert">{{ error }}</div>
          }
          <main id="main"><router-outlet /></main>
          <footer>
            Resolve / Smart Helpdesk
            <span
              >Simulated banking support · Please use fictional
              information</span
            >
          </footer>
        </div>
      </div>
    } @else {
      <router-outlet />
    }
  `,
})
export class AppComponent {
  api = inject(Api);
  router = inject(Router);
  error = "";
  async logout() {
    try {
      await this.api.logout();
      await this.router.navigateByUrl("/login");
    } catch (e) {
      this.error = message(e);
    }
  }
}
