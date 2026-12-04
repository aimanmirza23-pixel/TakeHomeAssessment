var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres").WithDataVolume();
var claimsDatabase = postgres.AddDatabase("claims");
var kafka = builder.AddKafka("kafka").WithKafkaUI();

builder.AddProject<Projects.ClaimsPlatform_Api>("claims-api", launchProfileName: "http")
    .WithReference(claimsDatabase)
    .WaitFor(claimsDatabase)
    .WithReference(kafka)
    .WaitFor(kafka)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithHttpHealthCheck("/health/live");

builder.Build().Run();