import { Injectable, inject, signal } from "@angular/core";
import {
  HttpClient,
  HttpErrorResponse,
  HttpParams,
} from "@angular/common/http";
import { firstValueFrom } from "rxjs";

export interface User {
  id: string;
  email: string;
  roles: string[];
  teamId: number | null;
}
export interface Category {
  id: number;
  code: string;
  displayName: string;
  assignedTeamId: number;
}
export interface Team {
  id: number;
  name: string;
}
export interface Catalog {
  categories: Category[];
  teams: Team[];
}
export interface Ticket {
  id: number;
  ticketNumber: string;
  title: string;
  description: string;
  status: string;
  needsReview: boolean;
  isDemo: boolean;
  category: string | null;
  categoryCode: string | null;
  currentCategoryId: number | null;
  predictedCategory: string | null;
  predictionScore: number | null;
  modelVersion: string | null;
  team: string | null;
  assignedAgentId: string | null;
  assignedAgent: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  classificationReviewedAtUtc: string | null;
  comments: {
    id: number;
    message: string;
    author: string;
    createdAtUtc: string;
  }[];
  history: {
    id: number;
    eventType: string;
    oldValue: string | null;
    newValue: string | null;
    by: string;
    createdAtUtc: string;
  }[];
}
export interface TicketPage {
  total: number;
  page: number;
  pageSize: number;
  items: Ticket[];
}
export interface Dashboard {
  total: number;
  needsReview: number;
  unclassified: number;
  active: number;
  resolved: number;
  demonstrationTickets: number;
  byStatus: { label: string; count: number }[];
  byCategory: { label: string; count: number }[];
}

@Injectable({ providedIn: "root" })
export class Api {
  private http = inject(HttpClient);
  user = signal<User | null>(null);
  ready = false;
  get staff() {
    return (
      this.user()?.roles.some((r) => r === "Admin" || r === "Agent") ?? false
    );
  }
  get admin() {
    return this.user()?.roles.includes("Admin") ?? false;
  }
  get agent() {
    return this.user()?.roles.includes("Agent") ?? false;
  }
  get customer() {
    return this.user()?.roles.includes("Customer") ?? false;
  }
  async init() {
    if (!this.ready) {
      try {
        this.user.set(await this.get<User>("/auth/me"));
      } catch {
        this.user.set(null);
      }
      this.ready = true;
    }
  }
  async csrf() {
    await this.get("/auth/csrf");
  }
  async login(email: string, password: string) {
    await this.csrf();
    await this.post("/auth/login", { email, password });
    this.ready = false;
    await this.init();
    await this.csrf();
  }
  async logout() {
    await this.post("/auth/logout", {});
    this.user.set(null);
    this.ready = true;
    await this.csrf();
  }
  get<T>(path: string, params: Record<string, string | number | boolean> = {}) {
    return firstValueFrom(this.http.get<T>("/api" + path, { params }));
  }
  post<T>(path: string, body: unknown) {
    return firstValueFrom(this.http.post<T>("/api" + path, body));
  }
  patch(path: string, body: unknown) {
    return firstValueFrom(this.http.patch("/api" + path, body));
  }
  put(path: string, body: unknown) {
    return firstValueFrom(this.http.put("/api" + path, body));
  }
  async export() {
    const blob = await firstValueFrom(
      this.http.get("/api/reports/export", { responseType: "blob" }),
    );
    const a = document.createElement("a");
    a.href = URL.createObjectURL(blob);
    a.download = "smart-helpdesk-tickets.csv";
    a.click();
    URL.revokeObjectURL(a.href);
  }
}
export function message(e: unknown): string {
  if (e instanceof HttpErrorResponse)
    return (
      e.error?.detail ||
      (e.status === 401
        ? "Your session has expired. Please sign in."
        : e.status === 0
          ? "Cannot connect to the helpdesk. Check that the API is running."
          : e.status === 400
            ? "Please check your entries and refresh if your session changed."
            : "The request could not be completed. Please try again.")
    );
  return "The request could not be completed. Please try again.";
}
export function statusLabel(s: string) {
  return s === "InProgress" ? "In Progress" : s;
}
