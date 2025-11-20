using Microsoft.EntityFrameworkCore;

namespace Infrastructure.PostgreSQL.Data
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
                entity.Property(e => e.Name).IsRequired();
                entity.Property(e => e.ApiKey);
                entity.Property(e => e.IsEnabled).IsRequired();
                entity.Property(e => e.VersionId).HasMaxLength(Domain.DomainConstraints.VersionIdMaxLength);
                entity.HasIndex(e => e.Name).IsUnique();
            });
        }
    }
}


