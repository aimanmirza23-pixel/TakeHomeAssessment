using System.Text.Json.Serialization;
using ClaimsPlatform.Api.Endpoints;
using ClaimsPlatform.Api.HealthChecks;
using ClaimsPlatform.Api.Middleware;
using ClaimsPlatform.Api.OpenApi;
using ClaimsPlatform.Application.Interfaces;
using ClaimsPlatform.Application.Services;
using ClaimsPlatform.Application.Validators;
using ClaimsPlatform.Infrastructure;
using ClaimsPlatform.Infrastructure.Persistence;
using FluentValidation;
using System.Reflection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((_, _, loggerConfiguration) =>
    loggerConfiguration
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .WriteTo.Console());

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SchemaFilter<StringEnumSchemaFilter>();
    var apiXml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    var applicationXml = Path.Combine(AppContext.BaseDirectory, "ClaimsPlatform.Application.xml");
    options.IncludeXmlComments(apiXml);
    options.IncludeXmlComments(applicationXml);
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgres", tags: new[] { "ready" })
    .AddCheck<KafkaHealthCheck>("kafka", tags: new[] { "ready" });
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<IClaimsApplicationService, ClaimsApplicationService>();
builder.Services.AddScoped<IValidator, SubmitClaimCommandValidator>();
builder.Services.AddScoped<IValidator, AssignClaimCommandValidator>();
builder.Services.AddScoped<IValidator, RequestInformationCommandValidator>();
builder.Services.AddScoped<IValidator, ProvideInformationCommandValidator>();
builder.Services.AddScoped<IValidator, AssessClaimCommandValidator>();
builder.Services.AddScoped<IValidator, SettleClaimCommandValidator>();
builder.Services.AddScoped<IValidator, RejectClaimCommandValidator>();
builder.Services.AddScoped<IValidator, GetClaimQueryValidator>();
builder.Services.AddScoped<IValidator, ClaimantClaimsQueryValidator>();
builder.Services.AddScoped<IValidator, ClaimWorkloadQueryValidator>();
builder.Services.AddScoped<IValidator, LiabilityExposureQueryValidator>();
builder.Services.AddScoped<IValidator, WorkloadSummaryQueryValidator>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();
app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await initializer.InitializeAsync(app.Lifetime.ApplicationStopping);

    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapDemoEndpoints();
}

app.MapGet("/health/live", () => TypedResults.Ok(new LivenessResponse("Healthy")))
    .WithName("GetLiveness")
    .WithSummary("Checks that the API process is responsive.")
    .WithOpenApi();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = async (context, report) =>
    {
        var response = new ReadinessResponse(
            report.Status.ToString(),
            report.Entries.ToDictionary(
                entry => entry.Key,
                entry => entry.Value.Status.ToString()));
        await context.Response.WriteAsJsonAsync(response);
    }
});

app.MapClaimEndpoints(app.Environment);
app.MapWorkloadEndpoints(app.Environment);
app.MapManagerEndpoints(app.Environment);

app.Run();

/// <summary>Indicates whether the API process is responsive.</summary>
public sealed record LivenessResponse(string Status);

/// <summary>Summarizes the state of the API's required dependencies.</summary>
public sealed record ReadinessResponse(string Status, IReadOnlyDictionary<string, string> Checks);

public partial class Program
{
}
