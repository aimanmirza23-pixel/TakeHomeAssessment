using System.Text.Json.Serialization;
using ClaimsPlatform.Api.Data;
using ClaimsPlatform.Api.Endpoints;
using ClaimsPlatform.Api.Events;
using ClaimsPlatform.Api.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);

var databasePath = builder.Configuration["Database:Path"] ?? "claims.db";

builder.Services.Configure<FormOptions>(options =>
    options.MultipartBodyLengthLimit = ClaimEvidenceLimits.MaximumRequestSizeBytes);

builder.Services.AddDbContext<ClaimsDbContext>(options =>
    options.UseSqlite($"Data Source={databasePath}"));

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();
builder.Services.AddOutbox(builder.Configuration);
builder.Services.AddSingleton<ClaimEventHub>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
    options.SwaggerDoc("v1", new()
    {
        Title = "APAC Claims API",
        Version = "v1",
        Description = "Claimant, officer and manager endpoints for the APAC claims assessment build."
    }));
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:4200")
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
    await db.Database.EnsureCreatedAsync();
    await db.Database.ExecuteSqlRawAsync(
        """
        CREATE TABLE IF NOT EXISTS ClaimEvidence (
            Id TEXT NOT NULL PRIMARY KEY,
            ClaimId TEXT NOT NULL,
            InformationRequestId TEXT NULL,
            FileName TEXT NOT NULL,
            Length INTEGER NOT NULL,
            UploadedBy TEXT NOT NULL,
            UploadedAt INTEGER NOT NULL,
            FOREIGN KEY (ClaimId) REFERENCES Claims (Id) ON DELETE CASCADE
        );
        CREATE INDEX IF NOT EXISTS IX_ClaimEvidence_ClaimId ON ClaimEvidence (ClaimId);
        CREATE TABLE IF NOT EXISTS ClaimEvidenceFiles (
            Id TEXT NOT NULL PRIMARY KEY,
            Content BLOB NOT NULL,
            FOREIGN KEY (Id) REFERENCES ClaimEvidence (Id) ON DELETE CASCADE
        );
        """);
    await DemoData.SeedAsync(db);
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", () => Results.Ok(new { status = "ready" }))
    .WithTags("System")
    .WithName("Health");

app.MapDemoEndpoints();
app.MapClaimantEndpoints();
app.MapOfficerEndpoints();
app.MapManagerEndpoints();
app.MapClaimEventEndpoints();

app.Run();

public partial class Program;
