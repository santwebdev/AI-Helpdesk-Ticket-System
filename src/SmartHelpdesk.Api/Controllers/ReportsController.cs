using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartHelpdesk.Api.Data;
using SmartHelpdesk.Api.Services;

namespace SmartHelpdesk.Api.Controllers;

[ApiController, Authorize, Route("api/reports")]
public class ReportsController(TicketService service) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<object> Dashboard()
    {
        var rows = await service.Visible(await service.Actor(User)).AsNoTracking().Include(t => t.CurrentCategory).ToListAsync();
        return new { total = rows.Count, needsReview = rows.Count(t => t.NeedsReview), unclassified = rows.Count(t => t.CurrentCategoryId == null),
            active = rows.Count(t => t.Status is TicketStatus.Open or TicketStatus.InProgress), resolved = rows.Count(t => t.Status is TicketStatus.Resolved or TicketStatus.Closed),
            demonstrationTickets = rows.Count(t => t.IsDemo),
            byStatus = Enum.GetValues<TicketStatus>().Select(s => new { label = s.ToString(), count = rows.Count(t => t.Status == s) }),
            byCategory = rows.GroupBy(t => t.CurrentCategory?.DisplayName ?? "Pending review").Select(g => new { label = g.Key, count = g.Count() }) };
    }
    [HttpGet("export")]
    public async Task<IActionResult> Export()
    {
        var rows = await service.Visible(await service.Actor(User)).AsNoTracking().Include(t => t.CurrentCategory).Include(t => t.PredictedCategory).Include(t => t.AssignedTeam).OrderBy(t => t.Id).ToListAsync();
        var b = new StringBuilder("TicketNumber,Title,Description,Status,OriginalPrediction,CurrentCategory,Team,NeedsReview,CreatedAtUtc,ModelVersion,PredictionScore,IsDemo\r\n");
        foreach (var t in rows)
            b.AppendLine(string.Join(",", new[] { t.TicketNumber, t.Title, t.Description, t.Status.ToString(), t.PredictedCategory?.Code, t.CurrentCategory?.Code,
                t.AssignedTeam?.Name, t.NeedsReview.ToString(), t.CreatedAtUtc.ToString("O"), t.ModelVersion, t.PredictionScore?.ToString(CultureInfo.InvariantCulture), t.IsDemo.ToString() }.Select(Csv)));
        return File(Encoding.UTF8.GetBytes(b.ToString()), "text/csv; charset=utf-8", "smart-helpdesk-tickets.csv");
    }
    public static string Csv(string? value)
    {
        value ??= "";
        if (value.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@' || value.StartsWith('\t') || value.StartsWith('\r')) value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
