using Microsoft.EntityFrameworkCore;
using Chakra.Application.Common;
using Chakra.Domain.Entities;
using Chakra.Domain.Entities.Common;
using Chakra.Infrastructure.Common;

namespace Chakra.Infrastructure;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions options) : base(options)
    {
    } 
    
    public DbSet<User> Users {get; set;}
    public DbSet<Premium> Premiums {get; set;}
    public DbSet<Installment> Installments {get; set;}
    public DbSet<OutboxMessage> OutboxMessages {get; set;}
    public DbSet<PaymentTransaction> PaymentTransactions {get; set;}
    public DbSet<JobRun> JobRuns {get; set;}

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<UserId>().HaveConversion<UserIdConverter>();
        configurationBuilder.Properties<PremiumId>().HaveConversion<PremiumIdConverter>();
        configurationBuilder.Properties<InstallmentId>().HaveConversion<InstallmentIdConverter>();
        configurationBuilder.Properties<OutboxMessageId>().HaveConversion<OutboxMessageIdConverter>();
        configurationBuilder.Properties<PaymentTransactionId>().HaveConversion<PaymentTransactionIdConverter>();
        configurationBuilder.Properties<JobRunId>().HaveConversion<JobRunIdConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
