using smartliving.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL;
using DotNetEnv;
using smartliving.Models; // Added this line
using Microsoft.AspNetCore.Mvc; // Added for [FromBody] etc.

// Define CORS policy name
var MyAllowSpecificOrigins = "_myAllowSpecificOrigins";

var builder = WebApplication.CreateBuilder(args);
Env.Load(); // Load environment variables from .env file
builder.Configuration.AddEnvironmentVariables();

// Add CORS services
builder.Services.AddCors(options =>
{
    options.AddPolicy(name: MyAllowSpecificOrigins,
                      policy  =>
                      {
                          // Allow your React app's development server
                          policy.WithOrigins("http://localhost:8080")
                                .AllowAnyHeader()
                                .AllowAnyMethod();
                      });
});

// Add services for the container.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDbContext<AppDb>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("PostDb"),
        npgsqlOptions => npgsqlOptions.UseNetTopologySuite()
    ));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// KronosSummarizer HTTP client pre configuration
var aiBase = builder.Configuration["AI:BaseUrl"]?.Trim();
var aiKey = builder.Configuration["AI:ApiKey"]?.Trim();

if (string.IsNullOrWhiteSpace(aiBase) || string.IsNullOrWhiteSpace(aiKey))
{
    Console.WriteLine("KronosSummarizer not configured - missing AI:BaseUrl or AI:ApiKey");
}
else
{
    builder.Services.AddHttpClient<KronosSummarizer>((sp, http) =>
    {
        http.BaseAddress = new Uri(aiBase);
        http.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        http.DefaultRequestHeaders.Remove("Authorization");
        http.DefaultRequestHeaders.Add("X-API-Key", aiKey);
        http.Timeout = TimeSpan.FromSeconds(30);
    });
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();

// Use CORS here
app.UseCors(MyAllowSpecificOrigins);

app.UseAuthorization();

app.MapControllers();

// Postgres Seed data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    if (!await db.Features.AnyAsync())
    {
        db.Features.AddRange(
            new Features { Geoid = "37067000100", SafetyScore = .82, WalkScore = .55, EnvironmentScore = .60, Demographics = .50 },
            new Features { Geoid = "37067000200", SafetyScore = .60, WalkScore = .75, EnvironmentScore = .62, Demographics = .48 }
        );
        await db.SaveChangesAsync();
    }
}

var api = app.MapGroup("/api");
api.MapGet("/health", () => Results.Ok(new { ok = true, ts = DateTime.UtcNow }));
api.MapGet("/config-check", (IConfiguration cfg) => new
{
    postDb = cfg.GetConnectionString("PostDb")?.Substring(0, 30) + "...",
    aiBase = cfg["AI:BaseUrl"],
    hasKey = !string.IsNullOrWhiteSpace(cfg["AI:ApiKey"])
});
api.MapGet("/dns", () =>
{
    try
    {
        var entry = System.Net.Dns.GetHostEntry("kronoslabs.org");
        return Results.Ok(new { addrs = entry.AddressList.Select(a => a.ToString()) });
    }
    catch (Exception ex)
    {
        return Results.Problem($"DNS failed: {ex.Message}");
    }
});
api.MapPost("/debug/ai", async (KronosSummarizer ai, CancellationToken ct) =>
{
    var sample = new [] { new RankedArea("demo", 0.9, new[] { "Safety: 0.8", "Walk: 0.6"}) };
    var s = await ai.SummarizeAsync(sample, new Weights(50, 30, 20, 0), ct);
    return Results.Ok(new { summary = s });
});

api.MapPost("/rank", async ([FromBody] Weights w, [FromServices] AppDb db) =>
{
    double sum = w.Safety + w.Walk + w.Environment + w.Demographics;
    if (sum <= 0) sum = 1;
    var ww = new
    {
        S = w.Safety / sum,
        W = w.Walk / sum,
        E = w.Environment / sum,
        D = w.Demographics / sum
    };

    var rows = await db.Features.AsNoTracking().ToListAsync();

    var ranked = rows.Select(r => new RankedArea(
        r.Geoid,
        r.SafetyScore * ww.S + r.WalkScore * ww.W + r.EnvironmentScore * ww.E + r.Demographics * ww.D,
        new[] { $"Safety: {r.SafetyScore}", $"Walkability: {r.WalkScore}", $"Environment: {r.EnvironmentScore}", $"Demographics: {r.Demographics}" }
    ))
    .OrderByDescending(r => r.Score)
    .Take(25);

    KronosSummarizer? summarizer = app.Services.GetService<KronosSummarizer>();

    var items = ranked.ToList();
    var summary = "";
    if (summarizer != null)
    {
        summary = await summarizer.SummarizeAsync(items, w, CancellationToken.None);
    }
    else
    {
        summary = "Summarization service not available.";
    }
    return Results.Ok(new {items, summary});
});

app.Run();