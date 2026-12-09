using Microsoft.EntityFrameworkCore;
using PaymentSystem.Domain.Entities;
using PaymentSystem.Domain.Repositories;

namespace PaymentSystem.DataAccess.Repositories;

public class UserRepository : IUserRepository
{
    private readonly PaymentDbContext dbContext;

    public UserRepository(PaymentDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
        => dbContext.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Email == email, cancellationToken);
}
