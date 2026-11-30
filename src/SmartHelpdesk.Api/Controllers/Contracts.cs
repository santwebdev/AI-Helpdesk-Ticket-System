using System.ComponentModel.DataAnnotations;
using SmartHelpdesk.Api.Data;

namespace SmartHelpdesk.Api.Controllers;

public record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);
public record CreateTicketRequest([Required, StringLength(160, MinimumLength = 3)] string Title, [Required, StringLength(6000, MinimumLength = 10)] string Description);
public record CommentRequest([Required, StringLength(4000, MinimumLength = 1)] string Message);
public record StatusRequest(TicketStatus Status);
public record ReviewRequest([Range(1, int.MaxValue)] int CategoryId);
public record TeamRequest([Range(1, int.MaxValue)] int TeamId);
public record CreateTeamRequest([Required, StringLength(100, MinimumLength = 2)] string Name);

public static class TicketView
{
    public static object Summary(Ticket t) => new
    {
        t.Id, t.TicketNumber, t.Title, t.Status, t.NeedsReview, t.IsDemo,
        category = t.CurrentCategory?.DisplayName, categoryCode = t.CurrentCategory?.Code,
        team = t.AssignedTeam?.Name, t.AssignedAgentId, assignedAgent = t.AssignedAgent?.Email,
        t.CreatedAtUtc, t.UpdatedAtUtc
    };
    public static object Detail(Ticket t, bool staff) => new
    {
        t.Id, t.TicketNumber, t.Title, t.Description, t.Status, t.NeedsReview, t.IsDemo,
        t.CurrentCategoryId, category = t.CurrentCategory?.DisplayName, categoryCode = t.CurrentCategory?.Code,
        predictedCategory = staff ? t.PredictedCategory?.DisplayName : null,
        predictedCategoryId = staff ? t.PredictedCategoryId : null,
        t.AssignedTeamId, team = t.AssignedTeam?.Name, t.AssignedAgentId, assignedAgent = t.AssignedAgent?.Email,
        modelVersion = staff ? t.ModelVersion : null, predictionScore = staff ? t.PredictionScore : null,
        t.ClassificationReviewedAtUtc, t.CreatedAtUtc, t.UpdatedAtUtc,
        comments = t.Comments.OrderBy(c => c.CreatedAtUtc).Select(c => new { c.Id, c.Message, author = c.Author.Email, c.CreatedAtUtc }),
        history = t.History.OrderBy(h => h.CreatedAtUtc).Select(h => new { h.Id, h.EventType, h.OldValue, h.NewValue, by = h.ChangedByUser?.Email ?? "System", h.CreatedAtUtc })
    };
}
