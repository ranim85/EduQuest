using System.Text.Json.Serialization;
using EduQuest.Api.Extensions;
using EduQuest.Api.Hubs;
using EduQuest.Api.Middleware;
using EduQuest.Api.Observability;
using EduQuest.Infrastructure;
using EduQuest.Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// ---------- Services
builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

builder.AddObservability();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration, builder.Environment);
builder.Services.AddAuthRateLimiting(builder.Configuration);

var app = builder.Build();

// ---------- HTTP pipeline
app.UseExceptionHandler();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                                   // /openapi/v1.json
    app.UseSwaggerUI(o =>                               // /swagger
    {
        o.SwaggerEndpoint("/openapi/v1.json", "EduQuest API v1");
        o.DocumentTitle = "EduQuest API";
    });
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseHsts();
}

app.UseBlazorFrameworkFiles();   // serves the Blazor WebAssembly client (_framework/*)
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<LiveHub>(LiveHub.Path);
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });          // process is up
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }); // DB reachable
app.MapFallback("/api/{**rest}", () => Results.NotFound());  // unknown API routes must not return the SPA
app.MapFallbackToFile("index.html");                          // client-side routing

var seed = app.Configuration.GetValue("Database:SeedDemoData", app.Configuration.GetValue("Seed:DemoData", true));
await DatabaseInitializer.InitializeAsync(app.Services, seed);

app.Run();

/// <summary>Exposed for WebApplicationFactory-based integration tests.</summary>
public partial class Program;
