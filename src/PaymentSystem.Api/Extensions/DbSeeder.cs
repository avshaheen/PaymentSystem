using Microsoft.EntityFrameworkCore;
using PaymentSystem.Application.Interfaces;
using PaymentSystem.DataAccess;
using PaymentSystem.Domain.Entities;
using PaymentSystem.Domain.Enums;

namespace PaymentSystem.Api.Extensions;

public static class DbSeeder
{
    public static WebApplication MigrateAndSeedDatabase(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
        var passwordHashService = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();

        dbContext.Database.Migrate();

        SeedPaymentProviders(dbContext);
        SeedUsers(dbContext, passwordHashService);

        return app;
    }

    private static void SeedPaymentProviders(PaymentDbContext dbContext)
    {
        if (dbContext.PaymentProviders.Any())
            return;

        var providers = new[]
        {
            PaymentProvider.Create("FAKEPAY", "FakePay Gateway", new[] { "USD", "EUR", "GBP", "AED" }, isActive: true),
            PaymentProvider.Create("LEGACYPAY", "LegacyPay", new[] { "USD" }, isActive: false)
        };

        // Saved one by one so the ids are 1 and 2, as the README says.
        foreach (var provider in providers)
        {
            dbContext.PaymentProviders.Add(provider);
            dbContext.SaveChanges();
        }
    }

    private static void SeedUsers(PaymentDbContext dbContext, IPasswordHashService passwordHashService)
    {
        if (dbContext.Users.Any())
            return;

        var users = new[]
        {
            (User: User.Create("admin@test.com", "System Admin", UserRole.Admin), Password: "Admin@123"),
            (User: User.Create("user1@test.com", "First User", UserRole.User), Password: "User1@123"),
            (User: User.Create("user2@test.com", "Second User", UserRole.User), Password: "User2@123")
        };

        foreach (var (user, password) in users)
        {
            user.SetPasswordHash(passwordHashService.HashPassword(user, password));
            dbContext.Users.Add(user);
            dbContext.SaveChanges();
        }
    }
}
