using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartHelpdesk.Api.Data;

namespace SmartHelpdesk.Api.Services;

public class ApiException(int status, string message) : Exception(message) { public int Status { get; } = status; }
public record Actor(string Id, string Role, int? TeamId)
{
    public bool Admin => Role == "Admin";
    public bool Agent => Role == "Agent";
}
public class TicketService(HelpdeskDbContext db, ITicketClassifier classifier, UserManager<AppUser> users)
{
    public async Task<Actor> Actor(ClaimsPrincipal principal)
    {
        var user = await users.GetUserAsync(principal) ?? throw new ApiException(401, "Please sign in.");
        var role = principal.IsInRole("Admin") ? "Admin" : principal.IsInRole("Agent") ? "Agent" : "Customer";
        return new(user.Id, role, user.TeamId);
    }
    public IQueryable<Ticket> Visible(Actor a) => a.Admin ? db.Tickets : a.Agent
        ? db.Tickets.Where(t => a.TeamId != null && t.AssignedTeamId == a.TeamId)
        : db.Tickets.Where(t => t.CustomerId == a.Id);

    public async Task<Ticket> Get(Actor a, int id) => await Visible(a).AsSplitQuery()
        .Include(t => t.CurrentCategory).Include(t => t.PredictedCategory).Include(t => t.AssignedTeam).Include(t => t.AssignedAgent)
        .Include(t => t.Comments).ThenInclude(c => c.Author)
        .Include(t => t.History).ThenInclude(h => h.ChangedByUser)
        .SingleOrDefaultAsync(t => t.Id == id) ?? throw new ApiException(404, "Ticket not found.");

    public async Task<Ticket> Create(Actor a, string title, string description)
    {
        if (a.Role != "Customer") throw new ApiException(403, "Only customers may create tickets.");
        var prediction = classifier.Predict(description.Trim());
        var category = prediction == null ? null : await db.Categories.SingleOrDefaultAsync(c => c.Code == prediction.Code);
        var ticket = new Ticket
        {
            TicketNumber = "HD-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(), Title = title.Trim(), Description = description.Trim(),
            CustomerId = a.Id, CurrentCategoryId = category?.Id, PredictedCategoryId = category?.Id,
            AssignedTeamId = category?.AssignedTeamId, NeedsReview = true,
            ModelVersion = prediction?.ModelVersion, PredictionScore = prediction?.Score
        };
        AddHistory(ticket, a.Id, "Created", null, "Open");
        AddHistory(ticket, null, category == null ? "ClassificationUnavailable" : "PredictedCategory", null, category?.Code ?? "Pending manual review");
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();
        return await Get(a, ticket.Id);
    }
    public static void AddHistory(Ticket t, string? by, string type, string? old, string? value) => t.History.Add(new() { ChangedByUserId = by, EventType = type, OldValue = old, NewValue = value });
    private static void RequireHandler(Actor a, Ticket t)
    {
        if (a.Admin) return;
        if (!a.Agent || a.TeamId == null || t.AssignedTeamId != a.TeamId || t.AssignedAgentId != a.Id)
            throw new ApiException(403, "Claim this team ticket before changing it.");
    }
    public async Task Claim(Actor a, int id)
    {
        if (!a.Agent) throw new ApiException(403, "Only a team agent may claim a ticket.");
        var t = await Get(a, id);
        if (t.Status == TicketStatus.Closed) throw new ApiException(409, "Closed tickets cannot be claimed.");
        if (t.AssignedAgentId != null) throw new ApiException(409, "This ticket has already been claimed.");
        t.AssignedAgentId = a.Id;
        AddHistory(t, a.Id, "Claimed", null, a.Id);
        await db.SaveChangesAsync();
    }
    public async Task Comment(Actor a, int id, string message)
    {
        var t = await Get(a, id);
        if (a.Agent) RequireHandler(a, t);
        if (t.Status == TicketStatus.Closed) throw new ApiException(409, "Closed tickets are read only.");
        t.Comments.Add(new() { AuthorId = a.Id, Message = message.Trim() });
        t.UpdatedAtUtc = DateTime.UtcNow;
        AddHistory(t, a.Id, "CommentAdded", null, null);
        await db.SaveChangesAsync();
    }
    public async Task ChangeStatus(Actor a, int id, TicketStatus status)
    {
        var t = await Get(a, id);
        RequireHandler(a, t);
        if ((int)status != (int)t.Status + 1 || !Enum.IsDefined(status)) throw new ApiException(409, "Use Open → In Progress → Resolved → Closed.");
        AddHistory(t, a.Id, "StatusChanged", t.Status.ToString(), status.ToString());
        t.Status = status;
        await db.SaveChangesAsync();
    }
    public async Task Review(Actor a, int id, int categoryId)
    {
        var t = await Get(a, id);
        RequireHandler(a, t);
        var category = await db.Categories.SingleOrDefaultAsync(c => c.Id == categoryId) ?? throw new ApiException(400, "Choose a supported category.");
        AddHistory(t, a.Id, t.CurrentCategoryId == categoryId ? "CategoryAccepted" : "CategoryCorrected", t.CurrentCategory?.Code, category.Code);
        var oldTeam = t.AssignedTeamId;
        t.CurrentCategoryId = category.Id;
        t.AssignedTeamId = category.AssignedTeamId;
        if (oldTeam != t.AssignedTeamId) AddHistory(t, a.Id, "TeamRouted", oldTeam?.ToString(), t.AssignedTeamId.ToString());
        await ClearIneligibleAssignment(t, a.Id);
        t.NeedsReview = false;
        t.ClassificationReviewedAtUtc = DateTime.UtcNow;
        t.ClassificationReviewedByUserId = a.Id;
        await db.SaveChangesAsync();
    }
    public async Task RequestReview(Actor a, int id)
    {
        var t = await Get(a, id);
        if (a.Role != "Customer" || t.CustomerId != a.Id) throw new ApiException(403, "Only the ticket owner can request review.");
        t.NeedsReview = true;
        t.ClassificationReviewedAtUtc = null;
        t.ClassificationReviewedByUserId = null;
        AddHistory(t, a.Id, "ReviewRequested", null, "Manual category review requested");
        await db.SaveChangesAsync();
    }
    public async Task ClearIneligibleAssignment(Ticket t, string by)
    {
        if (t.AssignedAgentId == null) return;
        var agent = await users.FindByIdAsync(t.AssignedAgentId);
        if (agent == null || agent.TeamId != t.AssignedTeamId || !await users.IsInRoleAsync(agent, "Agent"))
        {
            AddHistory(t, by, "AgentUnassigned", t.AssignedAgentId, null);
            t.AssignedAgentId = null;
        }
    }
}
