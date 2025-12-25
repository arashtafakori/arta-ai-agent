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
        public DbSet<ChatOptionEntity> ChatOptions { get; set; } = default!;
        public DbSet<ChatSessionEntity> ChatSessions { get; set; } = default!;
        public DbSet<ChatMessageEntity> ChatMessages { get; set; } = default!;
        public DbSet<ChatMessageLogEntity> ChatMessageLogs { get; set; } = default!;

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
                entity.Property(e => e.UserId).IsRequired().HasMaxLength(Domain.DomainConstraints.Length100);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(Domain.DomainConstraints.Length250);
                entity.Property(e => e.Enabled).IsRequired();
                entity.Property(e => e.PayloadJson).IsRequired().HasMaxLength(Domain.DomainConstraints.Length20000);
                entity.Property(e => e.UpdatedAt).IsRequired();

                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.Name).IsUnique();
            });

            modelBuilder.Entity<ChatOptionEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasMaxLength(Domain.DomainConstraints.IdMaxLength);
                entity.Property(e => e.UserId).IsRequired();
                entity.Property(e => e.Name).IsRequired();
                entity.Property(e => e.Enabled).IsRequired();
                entity.Property(e => e.Protected).IsRequired();
                entity.Property(e => e.PayloadJson).IsRequired();
                entity.Property(e => e.UpdatedAt).IsRequired();

                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.Name).IsUnique();
            });

            modelBuilder.Entity<ChatSessionEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasMaxLength(Domain.DomainConstraints.IdMaxLength);
                entity.Property(e => e.UserId).IsRequired().HasMaxLength(Domain.DomainConstraints.Length100);
                entity.Property(e => e.Title).HasMaxLength(Domain.DomainConstraints.Length250);
                entity.Property(e => e.LastSummary).HasMaxLength(Domain.DomainConstraints.Length5000);
                entity.Property(e => e.IsPinned).IsRequired();
                entity.Property(e => e.IsTemporaryChat).IsRequired();
                entity.Property(e => e.VersionId).HasMaxLength(Domain.DomainConstraints.VersionIdMaxLength);
                entity.Property(e => e.UpdatedAt).IsRequired();
                entity.Property(e => e.CreatedAt).IsRequired();

                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.IsPinned);
                entity.HasIndex(e => e.UpdatedAt);
                entity.HasIndex(e => e.CreatedAt);
            });

            modelBuilder.Entity<ChatMessageEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasMaxLength(Domain.DomainConstraints.IdMaxLength);
                entity.Property(e => e.UserId).IsRequired().HasMaxLength(Domain.DomainConstraints.Length100);
                entity.Property(e => e.ChatSessionId).IsRequired().HasMaxLength(Domain.DomainConstraints.IdMaxLength);
                entity.Property(e => e.Sender).IsRequired().HasMaxLength(10);
                entity.Property(e => e.Content).IsRequired().HasMaxLength(Domain.DomainConstraints.Length5000);
                entity.Property(e => e.SentAt).IsRequired();
                entity.Property(e => e.IsError).IsRequired();
                entity.Property(e => e.ErrorDetails).HasMaxLength(Domain.DomainConstraints.Length1000);
                entity.Property(e => e.VersionId).HasMaxLength(Domain.DomainConstraints.VersionIdMaxLength);
                entity.Property(e => e.UpdatedAt).IsRequired();

                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.ChatSessionId);
                entity.HasIndex(e => e.SentAt);
                
                // Configure relationship
                entity.HasOne<ChatSessionEntity>()
                    .WithMany()
                    .HasForeignKey(e => e.ChatSessionId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ChatMessageLogEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasMaxLength(Domain.DomainConstraints.IdMaxLength);
                entity.Property(e => e.ChatSessionId).IsRequired().HasMaxLength(Domain.DomainConstraints.IdMaxLength);
                entity.Property(e => e.UserId).HasMaxLength(Domain.DomainConstraints.Length100);
                entity.Property(e => e.ProviderId).IsRequired().HasMaxLength(Domain.DomainConstraints.IdMaxLength);
                entity.Property(e => e.ProviderName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.ModelId).IsRequired().HasMaxLength(Domain.DomainConstraints.IdMaxLength);
                entity.Property(e => e.ModelName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.ModelVersion).IsRequired().HasMaxLength(100);
                entity.Property(e => e.MessageType).IsRequired().HasMaxLength(10);
                entity.Property(e => e.ParentLogId).HasMaxLength(Domain.DomainConstraints.IdMaxLength);
                entity.Property(e => e.CreatedAt).IsRequired();

                entity.HasIndex(e => e.ChatSessionId);
                entity.HasIndex(e => e.CreatedAt);
                entity.HasIndex(e => e.MessageId);

                // Configure relationship
                entity.HasOne<ChatSessionEntity>()
                    .WithMany()
                    .HasForeignKey(e => e.ChatSessionId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}


