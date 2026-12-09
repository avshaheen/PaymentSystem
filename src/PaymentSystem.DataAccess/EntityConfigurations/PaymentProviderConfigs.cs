using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentSystem.Domain.Entities;

namespace PaymentSystem.DataAccess.EntityConfigurations;

public class PaymentProviderConfigs : IEntityTypeConfiguration<PaymentProvider>
{
    public void Configure(EntityTypeBuilder<PaymentProvider> builder)
    {
        builder.ToTable("PaymentProviders");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.SupportedCurrencies).HasMaxLength(200).IsUnicode(false).IsRequired();

        builder.HasIndex(x => x.Code).IsUnique();
    }
}
