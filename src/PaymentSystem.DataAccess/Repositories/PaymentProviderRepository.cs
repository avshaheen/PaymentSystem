using Microsoft.EntityFrameworkCore;
using PaymentSystem.Domain.Entities;
using PaymentSystem.Domain.Repositories;

namespace PaymentSystem.DataAccess.Repositories;

public class PaymentProviderRepository : IPaymentProviderRepository
{
    private readonly PaymentDbContext dbContext;

    public PaymentProviderRepository(PaymentDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public Task<PaymentProvider?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => dbContext.PaymentProviders.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<List<PaymentProvider>> GetAllAsync(CancellationToken cancellationToken = default)
        => dbContext.PaymentProviders.OrderBy(x => x.Name).ToListAsync(cancellationToken);

    public Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default)
        => dbContext.PaymentProviders.AnyAsync(x => x.Code == code, cancellationToken);

    public void Add(PaymentProvider provider) => dbContext.PaymentProviders.Add(provider);
}
