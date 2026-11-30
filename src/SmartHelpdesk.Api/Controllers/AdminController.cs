using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartHelpdesk.Api.Data;
using SmartHelpdesk.Api.Services;

namespace SmartHelpdesk.Api.Controllers;

[ApiController, Authorize(Roles = "Admin"), Route("api/admin")]
public class AdminController(HelpdeskDbContext db, UserManager<AppUser> users, TicketService service) : ControllerBase
{
    [HttpGet("agents")]
    public async Task<object> Agents() => (await users.GetUsersInRoleAsync("Agent")).Select(u => new { u.Id, u.Email, u.TeamId });
    [HttpPost("teams")]
    public async Task<IActionResult> CreateTeam(CreateTeamRequest request)
    {
        var name = request.Name.Trim();
        if (name.Length < 2) throw new ApiException(400, "Enter a team name.");
        if (await db.Teams.AnyAsync(t => t.Name.ToLower() == name.ToLower())) throw new ApiException(409, "Team already exists.");
        var team = new Team { Name = name }; db.Teams.Add(team); await db.SaveChangesAsync(); return Ok(new { team.Id, team.Name });
    }
    [HttpPut("agents/{id}/team")]
    public async Task<IActionResult> ChangeAgentTeam(string id, TeamRequest request)
    {
        var user = await users.FindByIdAsync(id) ?? throw new ApiException(404, "Agent not found.");
        if (!await users.IsInRoleAsync(user, "Agent")) throw new ApiException(400, "User is not an agent.");
        if (!await db.Teams.AnyAsync(t => t.Id == request.TeamId)) throw new ApiException(400, "Team not found.");
        user.TeamId = request.TeamId;
        var by = (await service.Actor(User)).Id;
        var assigned = await db.Tickets.Where(t => t.AssignedAgentId == id && t.AssignedTeamId != request.TeamId).ToListAsync();
        foreach (var t in assigned) { TicketService.AddHistory(t, by, "AgentUnassigned", id, null); t.AssignedAgentId = null; }
        await db.SaveChangesAsync(); return NoContent();
    }
    [HttpPut("categories/{id:int}/team")]
    public async Task<IActionResult> ChangeCategoryTeam(int id, TeamRequest request)
    {
        var category = await db.Categories.FindAsync(id) ?? throw new ApiException(404, "Category not found.");
        if (!await db.Teams.AnyAsync(t => t.Id == request.TeamId)) throw new ApiException(400, "Team not found.");
        category.AssignedTeamId = request.TeamId;
        var by = (await service.Actor(User)).Id;
        var tickets = await db.Tickets.Where(t => t.CurrentCategoryId == id && t.AssignedTeamId != request.TeamId).ToListAsync();
        foreach (var t in tickets)
        {
            TicketService.AddHistory(t, by, "MappingTeamChanged", t.AssignedTeamId?.ToString(), request.TeamId.ToString());
            t.AssignedTeamId = request.TeamId;
            await service.ClearIneligibleAssignment(t, by);
        }
        await db.SaveChangesAsync(); return NoContent();
    }
}

[ApiController, Authorize, Route("api/catalog")]
public class CatalogController(HelpdeskDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<object> Get() => new
    {
        teams = await db.Teams.OrderBy(t => t.Name).Select(t => new { t.Id, t.Name }).ToListAsync(),
        categories = await db.Categories.OrderBy(c => c.DisplayName).Select(c => new { c.Id, c.Code, c.DisplayName, c.AssignedTeamId }).ToListAsync()
    };
}
