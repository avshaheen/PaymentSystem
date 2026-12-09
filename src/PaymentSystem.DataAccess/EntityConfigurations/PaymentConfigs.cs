using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentSystem.Domain.Entities;

namespace PaymentSystem.DataAccess.EntityConfigurations;

public class PaymentConfigs : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(x => x.Id);

        builder.OwnsOne(x => x.Money, money =>
        {
            money.Property(x => x.Amount)
                .HasColumnName("Amount")
                .HasPrecision(19, 4)
                .IsRequired();

            money.Property(x => x.Currency)
                .HasColumnName("Currency")
                .HasMaxLength(3)
                .IsFixedLength()
                .IsUnicode(false)
                .IsRequired();
        });
        builder.Navigation(x => x.Money).IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.IdempotencyKey).HasMaxLength(100);
        builder.Property(x => x.RequestHash).HasMaxLength(64).IsFixedLength().IsUnicode(false);
        builder.Property(x => x.ProviderReference).HasMaxLength(100);
        builder.Property(x => x.FailureReason).HasMaxLength(500);
        builder.Property(x => x.RowVersion).IsRowVersion();

        // Foreign keys only; the domain refers to other aggregates by id.
        builder.HasOne<PaymentProvider>()
            .WithMany()
            .HasForeignKey(x => x.ProviderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.StatusHistory)
            .WithOne()
            .HasForeignKey(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.StatusHistory)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // See README "Index choices"
        builder.HasIndex(x => new { x.UserId, x.Status, x.CreationTime })
            .HasDatabaseName("IX_Payments_UserId_Status_CreationTime");

        builder.HasIndex(x => new { x.UserId, x.IdempotencyKey })
            .IsUnique()
            .HasFilter("[IdempotencyKey] IS NOT NULL")
            .HasDatabaseName("UX_Payments_UserId_IdempotencyKey");

        builder.HasIndex(x => new { x.Status, x.NextRetryAt })
            .HasFilter("[Status] IN (N'Pending', N'Processing', N'Failed')")
            .HasDatabaseName("IX_Payments_Status_NextRetryAt");

        // The report index (CreationTime INCLUDE ...) is created in the AddDailyPaymentReport
        // migration, because EF can't INCLUDE the owned Money columns.
    }
}
