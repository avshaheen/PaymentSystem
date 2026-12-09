using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PaymentSystem.Application.Interfaces;
using PaymentSystem.DataAccess.Queries;
using PaymentSystem.DataAccess.Repositories;
using PaymentSystem.Domain.Common;
using PaymentSystem.Domain.Repositories;

namespace PaymentSystem.DataAccess.Extensions;

public static class IServiceCollectionExtensions
{
    public static IServiceCollection AddDataAccess(this IServiceCollection services, string connectionString)
    {
        var migrationAssembly = typeof(PaymentDbContext).Assembly.FullName;

        services.AddDbContext<PaymentDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                x => x.MigrationsAssembly(migrationAssembly)
                    .EnableRetryOnFailure(3)));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<PaymentDbContext>());
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IPaymentProviderRepository, PaymentProviderRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPaymentQueries, PaymentQueries>();

        return services;
    }
}
