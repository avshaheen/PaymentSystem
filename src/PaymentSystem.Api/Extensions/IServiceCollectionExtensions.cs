using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PaymentSystem.Api.Authorization;
using PaymentSystem.Api.FakeProvider;
using PaymentSystem.Api.Filters;
using PaymentSystem.Application.Authorization;
using PaymentSystem.Application.Configurations;
using PaymentSystem.Application.Services;
using PaymentSystem.Domain.Enums;
using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;

namespace PaymentSystem.Api.Extensions;

public static class IServiceCollectionExtensions
{
    public static IServiceCollection AddProjectConfigurations(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtConfigs>(configuration.GetSection(nameof(JwtConfigs)));
        services.Configure<PaymentProcessingConfigs>(configuration.GetSection(nameof(PaymentProcessingConfigs)));
        services.Configure<SimulationConfigs>(configuration.GetSection(nameof(SimulationConfigs)));

        return services;
    }

    public static IServiceCollection AddProjectServices(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        services.AddScoped<PaymentService>();
        services.AddScoped<PaymentProcessor>();
        services.AddScoped<ProviderService>();
        services.AddScoped<ReportService>();

        // Fake provider (Service B)
        services.AddSingleton<ChargeStore>();

        return services;
    }

    public static IServiceCollection AddProjectAuthentication(this IServiceCollection services, JwtConfigs jwtConfigs)
    {
        if (Encoding.UTF8.GetByteCount(jwtConfigs.Secret) < 32)
            throw new InvalidOperationException("JwtConfigs:Secret must be at least 32 bytes long.");

        // Keep claim names exactly as they are in the token ("sub", "role", "permission").
        JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();
        Microsoft.IdentityModel.JsonWebTokens.JsonWebTokenHandler.DefaultInboundClaimTypeMap.Clear();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtConfigs.Secret)),
                    ValidateIssuer = true,
                    ValidIssuer = jwtConfigs.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtConfigs.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = JwtRegisteredClaimNames.Sub,
                    RoleClaimType = CustomClaimTypes.Role
                };

                // Return 401 / 403 as ProblemDetails like every other error.
                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        await context.HttpContext.WriteProblemAsync(
                            StatusCodes.Status401Unauthorized,
                            "Unauthorized",
                            "A valid bearer token is required.");
                    },
                    OnForbidden = async context =>
                    {
                        await context.HttpContext.WriteProblemAsync(
                            StatusCodes.Status403Forbidden,
                            "Forbidden",
                            "You don't have permission to do this.");
                    }
                };
            });

        return services;
    }

    public static IServiceCollection AddProjectAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            // One policy per permission constant.
            typeof(Permissions)
                .GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(x => x.IsLiteral && x.FieldType == typeof(string))
                .Select(x => (string)x.GetRawConstantValue()!)
                .ToList()
                .ForEach(permission =>
                {
                    options.AddPolicy(permission, policy =>
                    {
                        policy.RequireAuthenticatedUser();
                        policy.Requirements.Add(new PermissionRequirement(permission));
                    });
                });

            options.AddPolicy(Policies.AdminOnly, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireRole(nameof(UserRole.Admin));
            });
        });

        services.AddSingleton<IAuthorizationHandler, PermissionHandler>();

        return services;
    }

    public static IServiceCollection AddProjectControllers(this IServiceCollection services)
    {
        services.AddRouting(options => options.LowercaseUrls = true);

        services
            .AddControllers(options => options.Filters.Add(typeof(ServiceReplyFilterAttribute)))
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddProblemDetails();

        return services;
    }

    public static IServiceCollection AddProjectSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Payment Processing & Compliance API",
                Version = "v1",
                Description = "Log in with POST /api/auth/login, then click Authorize and paste the accessToken."
            });

            options.SupportNonNullableReferenceTypes();

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                In = ParameterLocation.Header,
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                BearerFormat = "JWT",
                Scheme = "Bearer"
            });
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    },
                    Array.Empty<string>()
                }
            });

            // XML comments from the controllers and the request/response models.
            foreach (var assembly in new[] { typeof(Program).Assembly, typeof(PaymentService).Assembly })
            {
                var xmlPath = Path.Combine(AppContext.BaseDirectory, $"{assembly.GetName().Name}.xml");
                if (File.Exists(xmlPath))
                    options.IncludeXmlComments(xmlPath);
            }
        });

        return services;
    }
}
