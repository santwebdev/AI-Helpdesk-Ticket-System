import { test, expect, Page } from "@playwright/test";

async function login(page: Page, name: string) {
  await page.goto("/login");
  await page.getByLabel("Email address").fill(name + "@demo.local");
  await page.getByLabel("Password", { exact: true }).fill("DemoHelpdesk!2026");
  await page.getByRole("button", { name: "Sign in →", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Overview." })).toBeVisible();
  await expect(
    page.getByRole("heading", { name: "Request activity", exact: true }),
  ).toBeVisible();
}
test("customer creates, agent reviews and resolves, customer sees the result", async ({
  browser,
}) => {
  const customerContext = await browser.newContext();
  const customer = await customerContext.newPage();
  await login(customer, "customer");
  await customer
    .getByRole("link", { name: "Create ticket", exact: false })
    .first()
    .click();
  const subject = "Browser workflow " + Date.now();
  await customer.getByLabel("Subject").fill(subject);
  await customer
    .getByLabel("What can we help you with?")
    .fill(
      "My new bank card has not arrived in the mail after three weeks. Where is my card delivery?",
    );
  await customer.getByRole("button", { name: "Submit request →" }).click();
  await expect(
    customer.getByRole("heading", { name: subject, exact: true }),
  ).toBeVisible();
  const path = new URL(customer.url()).pathname;
  const agentContext = await browser.newContext();
  const agent = await agentContext.newPage();
  await login(agent, "cards");
  await agent.goto(path);
  await agent
    .getByRole("button", { name: "Claim ticket", exact: true })
    .click();
  await expect(
    agent.getByRole("button", { name: "Start working →" }),
  ).toBeVisible();
  await agent
    .getByRole("button", { name: "Accept category", exact: true })
    .click();
  await expect(agent.getByText("Reviewed", { exact: true })).toBeVisible();
  await agent.getByRole("button", { name: "Start working →" }).click();
  await expect(
    agent.getByRole("button", { name: "Mark resolved ✓" }),
  ).toBeVisible();
  await agent
    .getByLabel("Add a comment")
    .fill(
      "Your replacement card is on the way. This is an automated browser-test demonstration.",
    );
  await agent.getByRole("button", { name: "Send comment →" }).click();
  await expect(
    agent.getByText(
      "Your replacement card is on the way. This is an automated browser-test demonstration.",
      { exact: true },
    ),
  ).toBeVisible();
  await agent.getByRole("button", { name: "Mark resolved ✓" }).click();
  await expect(agent.locator(".status.Resolved")).toBeVisible();
  await customer.reload();
  await expect(customer.locator(".status.Resolved")).toBeVisible();
  await expect(
    customer.getByText(
      "Your replacement card is on the way. This is an automated browser-test demonstration.",
      { exact: true },
    ),
  ).toBeVisible();
  await customerContext.close();
  await agentContext.close();
});
test("admin configuration and mobile workspace render", async ({ page }) => {
  await login(page, "admin");
  await page.getByRole("link", { name: "Configuration", exact: false }).click();
  await expect(
    page.getByRole("heading", { name: "Category routing", exact: true }),
  ).toBeVisible();
  await expect(
    page.getByRole("heading", { name: "Agent membership" }),
  ).toBeVisible();
  await page.goto("/dashboard");
  await expect(
    page.getByRole("heading", { name: "Request activity", exact: true }),
  ).toBeVisible();
  await page.screenshot({
    path: "../../artifacts/preview-desktop.png",
    fullPage: true,
  });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.goto("/dashboard");
  await expect(page.getByRole("heading", { name: "Overview." })).toBeVisible();
  await expect(
    page.getByRole("heading", { name: "Request activity", exact: true }),
  ).toBeVisible();
  await page.screenshot({
    path: "../../artifacts/preview-mobile.png",
    fullPage: true,
  });
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth <= window.innerWidth,
    ),
  ).toBeTruthy();
});

test("login errors, empty customer queue, logout and session renewal work", async ({
  page,
}) => {
  await page.goto("/login");
  await page.getByLabel("Email address").fill("customer2@demo.local");
  await page.getByLabel("Password", { exact: true }).fill("WrongPassword!2026");
  await page.getByRole("button", { name: "Sign in →", exact: true }).click();
  await expect(page.getByRole("alert")).toContainText("incorrect");
  await page.getByLabel("Password", { exact: true }).fill("DemoHelpdesk!2026");
  await page.getByRole("button", { name: "Sign in →", exact: true }).click();
  await expect(
    page.getByRole("heading", { name: "Request activity", exact: true }),
  ).toBeVisible();
  await page.getByRole("link", { name: "My tickets", exact: false }).click();
  await expect(
    page.getByRole("heading", { name: "No tickets to show", exact: true }),
  ).toBeVisible();
  await page.getByRole("button", { name: "Sign out", exact: true }).click();
  await expect(
    page.getByRole("heading", { name: "Sign in to your workspace" }),
  ).toBeVisible();
  await page.goto("/tickets");
  await expect(
    page.getByRole("heading", { name: "Sign in to your workspace" }),
  ).toBeVisible();
  await login(page, "customer2");
});
