using Microsoft.EntityFrameworkCore;

namespace Infrastructure.InMemory.Data
{
    public class ServiceDBContext : DbContext
    {
        public ServiceDBContext(DbContextOptions<ServiceDBContext> options) : base(options)
        {
        }

        public DbSet<AiAgentEntity> AiAgents { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AiAgentEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasMaxLength(Domain.DomainConstraints.IdMaxLength);
                entity.Property(e => e.Service).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Configuration).HasMaxLength(20000);
                entity.Property(e => e.IsEnabled).IsRequired();
                entity.Property(e => e.VersionId).HasMaxLength(Domain.DomainConstraints.VersionIdMaxLength);
                entity.HasIndex(e => e.Name).IsUnique();
            });
        }
    }
}


