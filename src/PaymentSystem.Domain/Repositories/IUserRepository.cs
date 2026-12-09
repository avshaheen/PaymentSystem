using PaymentSystem.Domain.Entities;

namespace PaymentSystem.Domain.Repositories;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
}
