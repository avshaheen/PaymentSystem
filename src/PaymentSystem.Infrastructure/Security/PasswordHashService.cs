using Microsoft.AspNetCore.Identity;
using PaymentSystem.Application.Interfaces;
using PaymentSystem.Domain.Entities;

namespace PaymentSystem.Infrastructure.Security;

// Uses ASP.NET Core Identity's PBKDF2 hasher (salted and iterated).
public class PasswordHashService : IPasswordHashService
{
    private readonly PasswordHasher<User> passwordHasher = new();

    public string HashPassword(User user, string password)
        => passwordHasher.HashPassword(user, password);

    public bool VerifyPassword(User user, string hashedPassword, string providedPassword)
        => passwordHasher.VerifyHashedPassword(user, hashedPassword, providedPassword) != PasswordVerificationResult.Failed;
}
