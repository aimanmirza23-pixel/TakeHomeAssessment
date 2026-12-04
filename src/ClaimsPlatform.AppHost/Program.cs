var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithImageTag("16-alpine")
    .WithDataVolume();
var claimsDatabase = postgres.AddDatabase("claims");
var kafka = builder.AddKafka("kafka").WithKafkaUI();

var api = builder.AddProject<Projects.ClaimsPlatform_Api>("claims-api", launchProfileName: "http")
    .WithReference(claimsDatabase)
    .WaitFor(claimsDatabase)
    .WithReference(kafka)
    .WaitFor(kafka)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithHttpHealthCheck("/health/live");

builder.AddViteApp("claims-frontend", "../../frontend", "start")
    .WithNpm()
    .WithEnvironment("API_HTTP", api.GetEndpoint("http"))
    .WaitFor(api);

builder.Build().Run();