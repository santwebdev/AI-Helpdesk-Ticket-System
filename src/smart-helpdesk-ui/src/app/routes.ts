import { inject } from "@angular/core";
import { CanActivateFn, Router, Routes } from "@angular/router";
import { Api } from "./api";
import { LoginComponent } from "./login";
import { DashboardComponent } from "./dashboard";
import {
  TicketsComponent,
  NewTicketComponent,
  TicketDetailComponent,
} from "./tickets";
import { SettingsComponent } from "./settings";

const authenticated: CanActivateFn = async () => {
  const api = inject(Api),
    router = inject(Router);
  await api.init();
  if (!api.user()) return router.parseUrl("/login");
  await api.csrf();
  return true;
};
const admin: CanActivateFn = () =>
  inject(Api).admin || inject(Router).parseUrl("/dashboard");
const customer: CanActivateFn = () =>
  inject(Api).customer || inject(Router).parseUrl("/tickets");
export const routes: Routes = [
  { path: "login", component: LoginComponent },
  {
    path: "dashboard",
    component: DashboardComponent,
    canActivate: [authenticated],
  },
  {
    path: "tickets",
    component: TicketsComponent,
    canActivate: [authenticated],
  },
  {
    path: "review",
    component: TicketsComponent,
    canActivate: [authenticated, admin],
    data: { review: true },
  },
  {
    path: "new",
    component: NewTicketComponent,
    canActivate: [authenticated, customer],
  },
  {
    path: "tickets/:id",
    component: TicketDetailComponent,
    canActivate: [authenticated],
  },
  {
    path: "settings",
    component: SettingsComponent,
    canActivate: [authenticated, admin],
  },
  { path: "", pathMatch: "full", redirectTo: "dashboard" },
  { path: "**", redirectTo: "dashboard" },
];
