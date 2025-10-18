using smartliving.Data;
using smartliving.Client.Pages;
using Microsoft.EntityFrameworkCore;
using smartliving.Components;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql.EntityFrameworkCore.PostgreSQL;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// builder.Services.AddDbContext<AppDb>(o => o.UseInMemoryDatabase("smartliving-dev"));
builder.Services.AddDbContext<AppDb>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("PostDb"),
        npgsqlOptions => npgsqlOptions.UseNetTopologySuite()
    ));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseWebAssemblyDebugging();

}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthorization();


app.UseAntiforgery();
app.MapControllers();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(smartliving.Client._Imports).Assembly);

// InMemory seed data
/*using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    if (!db.Features.Any())
    {
        db.Features.AddRange(new Features
        {
            Geoid = "37067000100",
            SafetyScore = 75.5,
            WalkScore = 80.0,
            EnvironmentScore = 65.0,
            Demographics = 70.0
        },
        new Features
        {
            Geoid = "37067000200",
            SafetyScore = 85.0,
            WalkScore = 90.0,
            EnvironmentScore = 75.0,
            Demographics = 80.0
        });
        await db.SaveChangesAsync();
    }
    ;
}
*/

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
api.MapPost("/rank", async([FromBody] Weights w, [FromServices] AppDb db) =>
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

    return Results.Ok(ranked);

});

app.Run();
public record Weights(
    double Safety,
    double Walk,
    double Environment,
    double Demographics
);

public record RankedArea(
    string Geoid,
    double Score,
    string[] Reasons
);

