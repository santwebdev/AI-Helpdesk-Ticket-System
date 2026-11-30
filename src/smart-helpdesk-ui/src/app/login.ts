import { ChangeDetectorRef, Component, inject } from "@angular/core";
import { Router } from "@angular/router";
import { Api, message } from "./api";
import { SHARED } from "./shared";

@Component({
  standalone: true,
  imports: SHARED,
  template: `
    <div class="login-page">
      <section class="login-story">
        <div class="brand light">
          <span class="brand-mark">r<span>·</span></span
          ><span>resolve<span class="brand-sub">SMART HELPDESK</span></span>
        </div>
        <div class="login-copy">
          <div class="eyebrow light-text">
            A LITTLE CLARITY. A BETTER EXPERIENCE.
          </div>
          <h1>Good support starts<br />with understanding.</h1>
          <p>
            One place to raise a concern, follow its progress, and connect with
            the right people.
          </p>
          <div class="story-pills">
            <span>Thoughtful routing</span><span>Human review</span
            ><span>Clear updates</span>
          </div>
        </div>
        <div class="login-art" aria-hidden="true">
          <div class="orbit orbit-one"></div>
          <div class="orbit orbit-two"></div>
          <div class="art-card">
            <span class="art-check">✓</span
            ><span
              >You're in good hands.<small
                >Your request is with the right team.</small
              ></span
            >
          </div>
        </div>
        <div class="login-foot">SIMULATED BANKING SUPPORT / M.TECH PROJECT</div>
      </section>
      <section class="login-form">
        <div class="login-form-inner">
          <span class="eyebrow">WELCOME BACK</span>
          <h2>Sign in to your workspace</h2>
          <p class="muted">Let’s get your next request moving.</p>
          @if (error) {
            <div class="error" role="alert">{{ error }}</div>
          }
          <form #form="ngForm" (ngSubmit)="submit()">
            <mat-form-field appearance="outline"
              ><mat-label>Email address</mat-label
              ><input
                matInput
                name="email"
                type="email"
                [(ngModel)]="email"
                required
                email
                autocomplete="username" /></mat-form-field
            ><mat-form-field appearance="outline"
              ><mat-label>Password</mat-label
              ><input
                matInput
                name="password"
                type="password"
                [(ngModel)]="password"
                required
                autocomplete="current-password" /></mat-form-field
            ><button
              mat-flat-button
              class="wide"
              [disabled]="busy || form.invalid"
            >
              {{ busy ? "Signing in…" : "Sign in →" }}
            </button>
          </form>
          <div class="demo-access">
            <span class="small-label">EXPLORE THE DEMO</span>
            <p>Choose a workspace to fill the local demo credentials.</p>
            <div class="demo-roles">
              <button
                mat-stroked-button
                type="button"
                (click)="demo('customer')"
              >
                Customer</button
              ><button mat-stroked-button type="button" (click)="demo('cards')">
                Cards agent</button
              ><button mat-stroked-button type="button" (click)="demo('admin')">
                Admin
              </button>
            </div>
            <span class="small"
              >For demonstration only. Use fictional ticket details.</span
            >
          </div>
        </div>
      </section>
    </div>
  `,
})
export class LoginComponent {
  api = inject(Api);
  cdr = inject(ChangeDetectorRef);
  router = inject(Router);
  email = "";
  password = "";
  busy = false;
  error = "";
  demo(role: string) {
    this.email = role + "@demo.local";
    this.password = "DemoHelpdesk!2026";
  }
  async submit() {
    this.busy = true;
    this.error = "";
    try {
      await this.api.login(this.email, this.password);
      await this.router.navigateByUrl("/dashboard");
    } catch (e) {
      this.error = message(e);
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }
}
