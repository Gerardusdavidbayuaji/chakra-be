using Chakra.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chakra.Infrastructure.Configuration;

public class PremiumConfiguration : IEntityTypeConfiguration<Premium>
{
    public void Configure(EntityTypeBuilder<Premium> builder)
    {
        builder.ToTable("Premiums");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Navigation(x => x.Installments).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(x => x.PaidInstallmentCount);
        builder.Ignore(x => x.RemainingAmount);
        builder.Ignore(x => x.NextDueDate);

        builder.Property(x => x.RemindersPaused)
            .HasDefaultValue(false);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.RemindersPausedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
