using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PaymentSystem.Application.Interfaces;
using PaymentSystem.Infrastructure.HostedServices;
using PaymentSystem.Infrastructure.ProviderClient;
using PaymentSystem.Infrastructure.Queues;
using PaymentSystem.Infrastructure.Security;
using Polly;

namespace PaymentSystem.Infrastructure.Extensions;

public static class IServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<PaymentChannel>();
        services.AddSingleton<IPaymentQueue>(sp => sp.GetRequiredService<PaymentChannel>());

        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHashService, PasswordHashService>();

        services.AddHostedService<PaymentProcessJob>();
        services.AddHostedService<FailedPaymentRetryJob>();

        services.AddFakeProviderClient(configuration);

        return services;
    }

    private static void AddFakeProviderClient(this IServiceCollection services, IConfiguration configuration)
    {
        var configs = configuration.GetSection(nameof(FakeProviderConfigs)).Get<FakeProviderConfigs>() ?? new FakeProviderConfigs();

        services
            .AddHttpClient<IPaymentProviderClient, FakeProviderService>(client =>
            {
                client.BaseAddress = new Uri(configs.BaseUrl);
                client.DefaultRequestHeaders.Add("X-Api-Key", configs.ApiKey);

                // Timeouts are handled by the resilience handler below.
                client.Timeout = Timeout.InfiniteTimeSpan;
            })
            .AddStandardResilienceHandler(options =>
            {
                // Retries timeouts, 5xx, 408 and 429 with exponential backoff.
                // POST is safe to retry here because every call carries an idempotency key.
                options.Retry.MaxRetryAttempts = configs.MaxRetryAttempts;
                options.Retry.BackoffType = DelayBackoffType.Exponential;
                options.Retry.UseJitter = true;
                options.Retry.Delay = TimeSpan.FromMilliseconds(configs.RetryBaseDelayMilliseconds);

                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(configs.AttemptTimeoutSeconds);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(configs.TotalTimeoutSeconds);

                // Has to be at least double the attempt timeout.
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(Math.Max(30, configs.AttemptTimeoutSeconds * 2));
            });
    }
}
