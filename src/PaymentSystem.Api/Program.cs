using PaymentSystem.Api.Extensions;
using PaymentSystem.Application.Configurations;
using PaymentSystem.DataAccess.Extensions;
using PaymentSystem.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("PaymentConnection")
    ?? throw new InvalidOperationException("Connection string 'PaymentConnection' is missing.");

var jwtConfigs = builder.Configuration.GetSection(nameof(JwtConfigs)).Get<JwtConfigs>()
    ?? throw new InvalidOperationException($"'{nameof(JwtConfigs)}' section is missing.");

builder.Services
    .AddProjectConfigurations(builder.Configuration)
    .AddProjectAuthentication(jwtConfigs)
    .AddProjectAuthorization()
    .AddProjectControllers()
    .AddProjectSwagger()
    .AddProjectServices()
    .AddDataAccess(connectionString)
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.MigrateAndSeedDatabase();

app.UseProjectPipeline();

app.MapControllers();

app.Run();
