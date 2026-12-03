using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartHelpdesk.Api.Data;
using SmartHelpdesk.Api.Services;
using Xunit;

namespace SmartHelpdesk.Tests;

public class HelpdeskFactory : WebApplicationFactory<Program>
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "helpdesk-tests-" + Guid.NewGuid().ToString("N"));
    public bool MissingModel { get; set; }
    public bool FailedPrediction { get; set; }
    public bool UnknownCategory { get; set; }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Paths:Database"] = Path.Combine(directory, "test.db"), ["Paths:Model"] = Path.Combine(directory, "missing.zip"), ["SeedDemo"] = "true"
        }));
        builder.ConfigureServices(services =>
        {
            if (MissingModel) return;
            services.RemoveAll<ITicketClassifier>();
            services.AddSingleton<ITicketClassifier>(new StubClassifier(this));
        });
    }
    private class StubClassifier(HelpdeskFactory factory) : ITicketClassifier
    {
        public Classification? Predict(string description) => factory.FailedPrediction ? null : new(factory.UnknownCategory ? "unsupported" : "card_arrival", .72f, "test-fixture-not-research");
    }
    public async Task<HttpClient> Login(string name)
    {
        var client = CreateClient(new() { AllowAutoRedirect = false, HandleCookies = true });
        await Csrf(client);
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = name + "@demo.local", password = DemoSeeder.Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await Csrf(client);
        return client;
    }
    public static async Task Csrf(HttpClient client)
    {
        var data = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", data.GetProperty("token").GetString());
    }
    public static async Task<JsonElement> Create(HttpClient customer)
    {
        var response = await customer.PostAsJsonAsync("/api/tickets", new { title = "Waiting for my card", description = "My new bank card has not arrived after two weeks." });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        // Release SQLite's pooled file handles before deleting this fixture's database.
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection(
            new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
            {
                DataSource = Path.Combine(directory, "test.db"),
                ForeignKeys = true
            }.ToString());
        Microsoft.Data.Sqlite.SqliteConnection.ClearPool(connection);
        if (Directory.Exists(directory)) Directory.Delete(directory, true);
    }
}

public class HelpdeskTests
{
    [Fact]
    public async Task CustomerOwnershipIsEnforcedForDetailsCommentsAndReview()
    {
        using var f = new HelpdeskFactory(); using var owner = await f.Login("customer"); using var other = await f.Login("customer2");
        var t = await HelpdeskFactory.Create(owner); var path = "/api/tickets/" + t.GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync(path + "/comments", new { message = "Unauthorized comment" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync(path + "/request-review", new { })).StatusCode);
        var list = await other.GetFromJsonAsync<JsonElement>("/api/tickets"); Assert.Equal(0, list.GetProperty("total").GetInt32());
    }
    [Fact]
    public async Task AgentMustBelongToTeamAndClaimBeforeMutation()
    {
        using var f = new HelpdeskFactory(); using var customer = await f.Login("customer"); using var cards = await f.Login("cards"); using var payments = await f.Login("payments"); using var cards2 = await f.Login("cards2");
        var t = await HelpdeskFactory.Create(customer); var path = "/api/tickets/" + t.GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NotFound, (await payments.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await payments.PostAsJsonAsync(path+"/claim",new{})).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await cards.PatchAsJsonAsync(path+"/status",new{status="InProgress"})).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,(await cards.PostAsJsonAsync(path+"/claim",new{})).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await cards2.PostAsJsonAsync(path+"/claim",new{})).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await cards2.PostAsJsonAsync(path+"/comments",new{message="Not my assignment"})).StatusCode);
    }
    [Fact]
    public async Task CorrectionPreservesOriginalPredictionReroutesAndRecordsHistory()
    {
        using var f=new HelpdeskFactory(); using var customer=await f.Login("customer");using var cards=await f.Login("cards");using var admin=await f.Login("admin");
        var t=await HelpdeskFactory.Create(customer);var id=t.GetProperty("id").GetInt32();var path="/api/tickets/"+id;
        Assert.Equal("Cards Support",t.GetProperty("team").GetString());
        await cards.PostAsJsonAsync(path+"/claim",new{});
        var catalog=await admin.GetFromJsonAsync<JsonElement>("/api/catalog");var category=catalog.GetProperty("categories").EnumerateArray().Single(c=>c.GetProperty("code").GetString()=="pending_transfer");
        Assert.Equal(HttpStatusCode.NoContent,(await cards.PostAsJsonAsync(path+"/category-review",new{categoryId=category.GetProperty("id").GetInt32()})).StatusCode);
        var changed=await admin.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal(t.GetProperty("currentCategoryId").GetInt32(),changed.GetProperty("predictedCategoryId").GetInt32());
        Assert.Equal("Transfers Support",changed.GetProperty("team").GetString());
        Assert.Equal(JsonValueKind.Null,changed.GetProperty("assignedAgentId").ValueKind);
        Assert.False(changed.GetProperty("needsReview").GetBoolean());
        var events=changed.GetProperty("history").EnumerateArray().Select(h=>h.GetProperty("eventType").GetString()).ToList();
        Assert.Contains("CategoryCorrected",events);Assert.Contains("TeamRouted",events);Assert.Contains("AgentUnassigned",events);
        Assert.Equal(HttpStatusCode.NotFound,(await cards.GetAsync(path)).StatusCode);
    }
    [Fact]
    public async Task StatusTransitionsAndCommentsProduceHistoryAndCustomerSeesResult()
    {
        using var f=new HelpdeskFactory();using var customer=await f.Login("customer");using var agent=await f.Login("cards");
        var t=await HelpdeskFactory.Create(customer);var path="/api/tickets/"+t.GetProperty("id").GetInt32();
        await agent.PostAsJsonAsync(path+"/claim",new{});
        Assert.Equal(HttpStatusCode.Conflict,(await agent.PatchAsJsonAsync(path+"/status",new{status="Resolved"})).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await customer.PatchAsJsonAsync(path+"/status",new{status="InProgress"})).StatusCode);
        foreach(var status in new[]{"InProgress","Resolved","Closed"}) Assert.Equal(HttpStatusCode.NoContent,(await agent.PatchAsJsonAsync(path+"/status",new{status})).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await agent.PatchAsJsonAsync(path+"/status",new{status="Open"})).StatusCode);
        var result=await customer.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal("Closed",result.GetProperty("status").GetString());
        Assert.Equal(3,result.GetProperty("history").EnumerateArray().Count(h=>h.GetProperty("eventType").GetString()=="StatusChanged"));
    }
    [Fact]
    public async Task MissingModelStillSavesTicketInAdminReviewQueue()
    {
        using var f=new HelpdeskFactory{MissingModel=true};using var customer=await f.Login("customer");using var admin=await f.Login("admin");
        var t=await HelpdeskFactory.Create(customer);
        Assert.True(t.GetProperty("needsReview").GetBoolean());Assert.Equal(JsonValueKind.Null,t.GetProperty("currentCategoryId").ValueKind);
        var list=await admin.GetFromJsonAsync<JsonElement>("/api/tickets?needsReview=true");
        Assert.Contains(list.GetProperty("items").EnumerateArray(),x=>x.GetProperty("id").GetInt32()==t.GetProperty("id").GetInt32());
    }
    [Fact]
    public async Task CommentsAcceptanceAndCustomerReviewRequestAreAudited()
    {
        using var f=new HelpdeskFactory();using var customer=await f.Login("customer");using var agent=await f.Login("cards");
        var t=await HelpdeskFactory.Create(customer);var path="/api/tickets/"+t.GetProperty("id").GetInt32();
        await agent.PostAsJsonAsync(path+"/claim",new{});
        Assert.Equal(HttpStatusCode.NoContent,(await agent.PostAsJsonAsync(path+"/category-review",new{categoryId=t.GetProperty("currentCategoryId").GetInt32()})).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,(await agent.PostAsJsonAsync(path+"/comments",new{message="We are checking your card delivery."})).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,(await customer.PostAsJsonAsync(path+"/request-review",new{})).StatusCode);
        var changed=await customer.GetFromJsonAsync<JsonElement>(path);
        Assert.True(changed.GetProperty("needsReview").GetBoolean());
        Assert.Equal("We are checking your card delivery.",changed.GetProperty("comments")[0].GetProperty("message").GetString());
        var events=changed.GetProperty("history").EnumerateArray().Select(h=>h.GetProperty("eventType").GetString()).ToArray();
        Assert.Contains("CategoryAccepted",events);Assert.Contains("CommentAdded",events);Assert.Contains("ReviewRequested",events);
    }
    [Fact]
    public async Task MappingAndMembershipChangesClearIneligibleAssignments()
    {
        using var f=new HelpdeskFactory();using var customer=await f.Login("customer");using var agent=await f.Login("cards");using var admin=await f.Login("admin");
        var t=await HelpdeskFactory.Create(customer);var path="/api/tickets/"+t.GetProperty("id").GetInt32();await agent.PostAsJsonAsync(path+"/claim",new{});
        var catalog=await admin.GetFromJsonAsync<JsonElement>("/api/catalog");var payments=catalog.GetProperty("teams").EnumerateArray().Single(t=>t.GetProperty("name").GetString()=="Payments Support").GetProperty("id").GetInt32();
        var me=await agent.GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal(HttpStatusCode.NoContent,(await admin.PutAsJsonAsync("/api/admin/agents/"+me.GetProperty("id").GetString()+"/team",new{teamId=payments})).StatusCode);
        var changed=await admin.GetFromJsonAsync<JsonElement>(path);Assert.Equal(JsonValueKind.Null,changed.GetProperty("assignedAgentId").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound,(await agent.GetAsync(path)).StatusCode); // current DB membership, not stale cookie
        Assert.Equal(HttpStatusCode.NoContent,(await admin.PutAsJsonAsync("/api/admin/categories/"+t.GetProperty("currentCategoryId").GetInt32()+"/team",new{teamId=payments})).StatusCode);
        changed=await admin.GetFromJsonAsync<JsonElement>(path);Assert.Equal("Payments Support",changed.GetProperty("team").GetString());
        var newTicket=await HelpdeskFactory.Create(customer);Assert.Equal("Payments Support",newTicket.GetProperty("team").GetString());
        Assert.Contains(changed.GetProperty("history").EnumerateArray(),h=>h.GetProperty("eventType").GetString()=="MappingTeamChanged");
    }
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task PredictionFailureAndUnknownLabelStillSave(bool unknown)
    {
        using var f=new HelpdeskFactory{FailedPrediction=!unknown,UnknownCategory=unknown};using var customer=await f.Login("customer");
        var t=await HelpdeskFactory.Create(customer);Assert.True(t.GetProperty("needsReview").GetBoolean());Assert.Equal(JsonValueKind.Null,t.GetProperty("currentCategoryId").ValueKind);
    }
    [Fact]
    public async Task DashboardExportAndAdminConfigurationRespectAccess()
    {
        using var f=new HelpdeskFactory();using var customer=await f.Login("customer");using var other=await f.Login("customer2");using var payments=await f.Login("payments");using var anonymous=f.CreateClient();
        var t=await HelpdeskFactory.Create(customer);var number=t.GetProperty("ticketNumber").GetString()!;
        var summary=await other.GetFromJsonAsync<JsonElement>("/api/reports/dashboard");Assert.Equal(0,summary.GetProperty("total").GetInt32());
        Assert.DoesNotContain(number,await other.GetStringAsync("/api/reports/export"));Assert.DoesNotContain(number,await payments.GetStringAsync("/api/reports/export"));Assert.Contains(number,await customer.GetStringAsync("/api/reports/export"));
        Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync("/api/reports/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync("/api/reports/export")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await customer.GetAsync("/api/admin/agents")).StatusCode);
    }
    [Fact]
    public async Task UnsafeRequestsRequireCsrfToken()
    {
        using var f=new HelpdeskFactory();using var client=f.CreateClient();
        Assert.Equal(HttpStatusCode.BadRequest,(await client.PostAsJsonAsync("/api/auth/login",new{email="customer@demo.local",password=DemoSeeder.Password})).StatusCode);
    }
    [Fact]
    public void ExportNeutralizesSpreadsheetFormulasAndEscapesQuotes()
    {
        Assert.Equal("\"'=SUM(1,2)\"",SmartHelpdesk.Api.Controllers.ReportsController.Csv("=SUM(1,2)"));
        Assert.Equal("\"say \"\"hi\"\"\"",SmartHelpdesk.Api.Controllers.ReportsController.Csv("say \"hi\""));
    }
}
