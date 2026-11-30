using Microsoft.AspNetCore.Identity;

namespace SmartHelpdesk.Api.Data;

public class AppUser : IdentityUser
{
    public int? TeamId { get; set; }
    public Team? Team { get; set; }
}
public class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
public class Category
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public int AssignedTeamId { get; set; }
    public Team AssignedTeam { get; set; } = null!;
}
public enum TicketStatus { Open, InProgress, Resolved, Closed }
public class Ticket
{
    public int Id { get; set; }
    public string TicketNumber { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public AppUser Customer { get; set; } = null!;
    public int? PredictedCategoryId { get; set; }
    public Category? PredictedCategory { get; set; }
    public int? CurrentCategoryId { get; set; }
    public Category? CurrentCategory { get; set; }
    public int? AssignedTeamId { get; set; }
    public Team? AssignedTeam { get; set; }
    public string? AssignedAgentId { get; set; }
    public AppUser? AssignedAgent { get; set; }
    public TicketStatus Status { get; set; }
    public bool NeedsReview { get; set; }
    public DateTime? ClassificationReviewedAtUtc { get; set; }
    public string? ClassificationReviewedByUserId { get; set; }
    public string? ModelVersion { get; set; }
    public float? PredictionScore { get; set; }
    public bool IsDemo { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid Version { get; set; } = Guid.NewGuid();
    public List<TicketComment> Comments { get; set; } = [];
    public List<TicketHistory> History { get; set; } = [];
}
public class TicketComment
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;
    public string AuthorId { get; set; } = "";
    public AppUser Author { get; set; } = null!;
    public string Message { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
public class TicketHistory
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;
    public string? ChangedByUserId { get; set; }
    public AppUser? ChangedByUser { get; set; }
    public string EventType { get; set; } = "";
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
