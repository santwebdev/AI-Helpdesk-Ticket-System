using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartHelpdesk.Api.Data;
using SmartHelpdesk.Api.Services;

namespace SmartHelpdesk.Api.Controllers;

[ApiController, Authorize, Route("api/tickets")]
public class TicketsController(TicketService service) : ControllerBase
{
    [HttpGet]
    public async Task<object> List([FromQuery] int page = 1, [FromQuery] int pageSize = 10, [FromQuery] TicketStatus? status = null,
        [FromQuery] bool? needsReview = null, [FromQuery] string? search = null, [FromQuery] int? categoryId = null, [FromQuery] bool unassigned = false)
    {
        if (page < 1 || page > 100000 || pageSize < 1 || pageSize > 100) throw new ApiException(400, "Use page >= 1 and page size 1–100.");
        if (status != null && !Enum.IsDefined(status.Value)) throw new ApiException(400, "Choose a supported status.");
        var query = service.Visible(await service.Actor(User)).AsNoTracking();
        if (status != null) query = query.Where(t => t.Status == status);
        if (needsReview != null) query = query.Where(t => t.NeedsReview == needsReview);
        if (categoryId != null) query = query.Where(t => t.CurrentCategoryId == categoryId);
        if (unassigned) query = query.Where(t => t.AssignedAgentId == null);
        if (!string.IsNullOrWhiteSpace(search))
        {
            if (search.Length > 160) throw new ApiException(400, "Search must be at most 160 characters.");
            query = query.Where(t => t.Title.Contains(search) || t.TicketNumber.Contains(search));
        }
        var total = await query.CountAsync();
        var rows = await query.Include(t => t.CurrentCategory).Include(t => t.AssignedTeam).Include(t => t.AssignedAgent)
            .OrderByDescending(t => t.CreatedAtUtc).ThenByDescending(t => t.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new { page, pageSize, total, items = rows.Select(TicketView.Summary) };
    }
    [HttpGet("{id:int}")]
    public async Task<object> Get(int id)
    {
        var actor = await service.Actor(User);
        return TicketView.Detail(await service.Get(actor, id), actor.Admin || actor.Agent);
    }
    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> Create(CreateTicketRequest request)
    {
        if (request.Title.Trim().Length < 3 || request.Description.Trim().Length < 10) throw new ApiException(400, "Provide a title and a description of at least 10 characters.");
        var t = await service.Create(await service.Actor(User), request.Title, request.Description);
        return Created($"/api/tickets/{t.Id}", TicketView.Detail(t, false));
    }
    [HttpPost("{id:int}/comments")]
    public async Task<IActionResult> Comment(int id, CommentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Message)) throw new ApiException(400, "Enter a comment.");
        await service.Comment(await service.Actor(User), id, request.Message); return NoContent();
    }
    [HttpPost("{id:int}/claim"), Authorize(Roles = "Agent")]
    public async Task<IActionResult> Claim(int id) { await service.Claim(await service.Actor(User), id); return NoContent(); }
    [HttpPatch("{id:int}/status"), Authorize(Roles = "Agent,Admin")]
    public async Task<IActionResult> Status(int id, StatusRequest request) { await service.ChangeStatus(await service.Actor(User), id, request.Status); return NoContent(); }
    [HttpPost("{id:int}/category-review"), Authorize(Roles = "Agent,Admin")]
    public async Task<IActionResult> Review(int id, ReviewRequest request) { await service.Review(await service.Actor(User), id, request.CategoryId); return NoContent(); }
    [HttpPost("{id:int}/request-review"), Authorize(Roles = "Customer")]
    public async Task<IActionResult> RequestReview(int id) { await service.RequestReview(await service.Actor(User), id); return NoContent(); }
}
