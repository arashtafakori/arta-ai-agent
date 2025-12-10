using Microsoft.EntityFrameworkCore;

namespace Infrastructure.InMemory.Data
{
    public class ServiceDBContext : DbContext
    {
        public ServiceDBContext(DbContextOptions<ServiceDBContext> options) : base(options)
        {
        }

        public DbSet<AiProviderEntity> AiProviders { get; set; } = default!;
        public DbSet<ConversationProfileEntity> ConversationProfiles { get; set; } = default!;
        public DbSet<ConversationTagEntity> ConversationTags { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AiProviderEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasMaxLength(Domain.DomainConstraints.IdMaxLength);
                entity.Property(e => e.Provider).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Configuration).HasMaxLength(20000);
                entity.Property(e => e.IsEnabled).IsRequired();
                entity.Property(e => e.VersionId).HasMaxLength(Domain.DomainConstraints.VersionIdMaxLength);
                entity.HasIndex(e => e.Name).IsUnique();
            });

            modelBuilder.Entity<ConversationProfileEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasMaxLength(Domain.DomainConstraints.IdMaxLength);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(Domain.DomainConstraints.Length100);
                entity.Property(e => e.ProfileVersion).IsRequired();
                entity.Property(e => e.IsEnabled).IsRequired();
                entity.Property(e => e.UserId).IsRequired().HasMaxLength(Domain.DomainConstraints.Length100);
                entity.Property(e => e.PayloadJson).IsRequired().HasMaxLength(Domain.DomainConstraints.Length20000);
                entity.Property(e => e.VersionId).HasMaxLength(Domain.DomainConstraints.VersionIdMaxLength);
                entity.Property(e => e.UpdatedAt).IsRequired();

                entity.HasIndex(e => e.Title);
                entity.HasIndex(e => e.UserId);
            });

            modelBuilder.Entity<ConversationTagEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasMaxLength(Domain.DomainConstraints.IdMaxLength);
                entity.Property(e => e.EntityName).IsRequired().HasMaxLength(Domain.DomainConstraints.Length100);
                entity.Property(e => e.TagType).IsRequired().HasMaxLength(Domain.DomainConstraints.Length100);
                entity.Property(e => e.TagName).IsRequired().HasMaxLength(Domain.DomainConstraints.Length250);
                entity.Property(e => e.VersionId).HasMaxLength(Domain.DomainConstraints.VersionIdMaxLength);
                entity.Property(e => e.UpdatedAt).IsRequired();

                entity.HasIndex(e => new { e.EntityName, e.TagType, e.TagName }).IsUnique();
            });
        }
    }
}


