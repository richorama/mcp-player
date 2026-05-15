using McpPlayer.Server.Hubs;
using McpPlayer.Server.Services;

var useStdio = args.Contains("--stdio");

var builder = WebApplication.CreateBuilder(args);

// Load local config (gitignored) for secrets
builder.Configuration.AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: true);

// When running as stdio MCP server, don't log to stdout (it corrupts the protocol)
if (useStdio)
{
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
}

// Core services
builder.Services.AddSingleton<SetlistParser>();
builder.Services.AddSingleton<QueueService>();
builder.Services.AddHttpClient<YouTubeAdapter>();
builder.Services.AddSingleton<TrackResolver>();
builder.Services.AddSingleton<MusicOrchestrator>();

// SignalR
builder.Services.AddSignalR().AddJsonProtocol(options =>
{
    options.PayloadSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

// MCP Server — stdio for VS Code, SSE for browser/other clients
var mcp = builder.Services.AddMcpServer().WithToolsFromAssembly();
if (useStdio)
    mcp.WithStdioServerTransport();
else
    mcp.WithHttpTransport();

// CORS for local dev
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

app.UseCors();
app.UseStaticFiles();

// SignalR hub
app.MapHub<PlayerHub>("/hub");

// SSE endpoint at /mcp (avoids conflicting with static files at /)
if (!useStdio)
    app.MapMcp("/mcp");

// REST API for direct access
app.MapPost("/api/queue", async (MusicOrchestrator orch, HttpContext ctx) =>
{
    var body = await ctx.Request.ReadFromJsonAsync<QueueRequest>();
    var state = await orch.QueueTrack(body!.Track, body.Position ?? "end");
    return Results.Ok(state);
});
app.MapPost("/api/queue/setlist", async (MusicOrchestrator orch, HttpContext ctx) =>
{
    var body = await ctx.Request.ReadFromJsonAsync<SetlistRequest>();
    var (state, tracks) = await orch.CreateQueueFromSetlist(body!.Setlist);
    return Results.Ok(new { state, tracks });
});
app.MapGet("/api/queue", (MusicOrchestrator orch) => Results.Ok(orch.GetQueue()));
app.MapPost("/api/skip", async (MusicOrchestrator orch) => Results.Ok(await orch.Skip()));
app.MapPost("/api/play", async (MusicOrchestrator orch) => { await orch.Play(); return Results.Ok(); });
app.MapPost("/api/pause", async (MusicOrchestrator orch) => { await orch.Pause(); return Results.Ok(); });
app.MapDelete("/api/queue", async (MusicOrchestrator orch) => Results.Ok(await orch.Clear()));
app.MapDelete("/api/history", async (MusicOrchestrator orch) => Results.Ok(await orch.ClearHistory()));
app.MapPost("/api/queue/jump/{index:int}", async (MusicOrchestrator orch, int index) => Results.Ok(await orch.JumpTo(index)));

// Fallback to index.html for SPA
app.MapFallbackToFile("index.html");

// Health check
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

record QueueRequest(string Track, string? Position);
record SetlistRequest(string Setlist);
