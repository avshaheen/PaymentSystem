using PaymentSystem.Domain.Common;
using PaymentSystem.Domain.Enums;

namespace PaymentSystem.Domain.Entities;

public class User : AggregateRoot<long>
{
    // for EF Core
    private User()
    {
        Email = string.Empty;
        FullName = string.Empty;
        PasswordHash = string.Empty;
    }

    public string Email { get; private set; }
    public string FullName { get; private set; }
    public string PasswordHash { get; private set; }
    public UserRole Role { get; private set; }

    public static User Create(string email, string fullName, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Email is required.");
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("Full name is required.");

        return new User
        {
            Email = email.Trim().ToLowerInvariant(),
            FullName = fullName.Trim(),
            Role = role
        };
    }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("Password hash is required.");

        PasswordHash = passwordHash;
    }
}
