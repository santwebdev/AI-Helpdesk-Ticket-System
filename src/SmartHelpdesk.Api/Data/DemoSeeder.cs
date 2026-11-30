using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartHelpdesk.Api.Services;
using SmartHelpdesk.ML;

namespace SmartHelpdesk.Api.Data;

public static class DemoSeeder
{
    public const string Password = "DemoHelpdesk!2026"; // Development-only public demo credential.
    public static async Task Seed(IServiceProvider services)
    {
        var db = services.GetRequiredService<HelpdeskDbContext>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<AppUser>>();
        foreach (var role in new[] { "Customer", "Agent", "Admin" }) if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new(role));
        var names = new[] { "Cards Support", "Payments Support", "Transfers Support", "ATM Support", "Account Support" };
        foreach (var name in names) if (!await db.Teams.AnyAsync(t => t.Name == name)) db.Teams.Add(new() { Name = name });
        await db.SaveChangesAsync();
        var teams = await db.Teams.ToDictionaryAsync(t => t.Name);
        var mappings = new[] { 0, 0, 1, 1, 2, 2, 3, 4 };
        for (var i = 0; i < ModelPipeline.Categories.Length; i++)
        {
            var code = ModelPipeline.Categories[i];
            if (!await db.Categories.AnyAsync(c => c.Code == code)) db.Categories.Add(new() { Code = code, DisplayName = Culture(code), AssignedTeamId = teams[names[mappings[i]]].Id });
        }
        await db.SaveChangesAsync();
        await EnsureUser("customer@demo.local", "Customer");
        await EnsureUser("customer2@demo.local", "Customer");
        await EnsureUser("admin@demo.local", "Admin");
        var agents = new[] { "cards", "payments", "transfers", "atm", "account" };
        for (var i = 0; i < agents.Length; i++) await EnsureUser(agents[i] + "@demo.local", "Agent", teams[names[i]].Id);
        await EnsureUser("cards2@demo.local", "Agent", teams[names[0]].Id);
        var customer = (await users.FindByEmailAsync("customer@demo.local"))!;
        var examples = new[] {
            ("Card delivery update", "My new card has not arrived in the mail after two weeks.", "card_arrival"),
            ("Card stopped working", "My physical card is not working when I try to use it.", "card_not_working"),
            ("Payment still pending", "My card payment has been pending for several days.", "pending_card_payment"),
            ("Payment was declined", "My card payment was declined at the grocery store.", "declined_card_payment"),
            ("Transfer taking too long", "My bank transfer is pending and has not completed.", "pending_transfer"),
            ("Cancel a transfer", "I need to cancel a bank transfer I sent by mistake.", "cancel_transfer"),
            ("Unexpected ATM charge", "I was charged an extra fee for a cash withdrawal at an ATM.", "cash_withdrawal_charge"),
            ("Forgot my passcode", "I forgot my passcode and cannot access my account.", "passcode_forgotten") };
        for (var i = 0; i < examples.Length; i++)
        {
            var number = $"DEMO-{i+1:000}";
            if (await db.Tickets.AnyAsync(t => t.TicketNumber == number)) continue;
            var e = examples[i]; var category = await db.Categories.SingleAsync(c => c.Code == e.Item3);
            var ticket = new Ticket { TicketNumber = number, Title = "[Demo] " + e.Item1, Description = e.Item2,
                CustomerId = customer.Id, CurrentCategoryId = category.Id, AssignedTeamId = category.AssignedTeamId,
                NeedsReview = true, IsDemo = true, CreatedAtUtc = DateTime.UtcNow.AddHours(-i * 3) };
            TicketService.AddHistory(ticket, null, "DemoCreated", null, "Demonstration fixture with a manually assigned category; not an AI prediction");
            db.Tickets.Add(ticket);
        }
        await db.SaveChangesAsync();

        async Task EnsureUser(string email, string role, int? team = null)
        {
            var user = await users.FindByEmailAsync(email);
            if (user == null)
            {
                user = new() { UserName = email, Email = email, EmailConfirmed = true, TeamId = team };
                var result = await users.CreateAsync(user, Password);
                if (!result.Succeeded) throw new Exception(string.Join("; ", result.Errors.Select(e => e.Description)));
            }
            if (!await users.IsInRoleAsync(user, role)) await users.AddToRoleAsync(user, role);
        }
    }
    private static string Culture(string value) => System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(value.Replace('_', ' '));
}
