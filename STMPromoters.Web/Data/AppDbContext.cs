using Microsoft.EntityFrameworkCore;
using STMPromoters.Web.Models;

namespace STMPromoters.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<PropertyListing> PropertyListings => Set<PropertyListing>();
    public DbSet<PostAdSubmission> PostAdSubmissions => Set<PostAdSubmission>();
    public DbSet<PostAdImage> PostAdImages => Set<PostAdImage>();
    public DbSet<AdminAccount> AdminAccounts => Set<AdminAccount>();
    public DbSet<AgentRegistration> AgentRegistrations => Set<AgentRegistration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<PostAdSubmission>(entity =>
        {
            // Use lowercase table name to match PostgreSQL unquoted identifier behavior
            entity.ToTable("postadsubmissions");
            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => e.Status);
            entity.Property(e => e.LandArea).HasPrecision(18, 2);
            entity.Property(e => e.BuiltupArea).HasPrecision(18, 2);
            entity.Property(e => e.PriceAmount).HasPrecision(18, 2);
            entity.Property(e => e.Name).HasMaxLength(150);
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.Email).HasMaxLength(250);
            entity.Property(e => e.Title).HasMaxLength(250);
            entity.Property(e => e.Price).HasMaxLength(100);
            entity.Property(e => e.Location).HasMaxLength(250);
            entity.Property(e => e.Description).HasMaxLength(4000);
            entity.Property(e => e.Amenities).HasMaxLength(1000);
            entity.HasIndex(e => e.AssignedAgentId);
            entity.HasOne(e => e.AssignedAgent)
                .WithMany(e => e.AssignedProperties)
                .HasForeignKey(e => e.AssignedAgentId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configure PostAdImage mapping
        modelBuilder.Entity<PostAdImage>(entity =>
        {
            entity.ToTable("postad_images");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).HasMaxLength(255);
            entity.Property(e => e.ContentType).HasMaxLength(100);
            entity.HasIndex(e => e.PostAdSubmissionId);
            entity.HasIndex(e => e.CreatedAt);
            entity.HasOne(e => e.PostAdSubmission).WithMany().HasForeignKey(e => e.PostAdSubmissionId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AdminAccount>(entity =>
        {
            entity.ToTable("adminaccounts");
            entity.HasKey(e => e.Username);
            entity.Property(e => e.Username).HasMaxLength(100);
            entity.Property(e => e.PasswordHash).IsRequired();
        });

        modelBuilder.Entity<AgentRegistration>(entity =>
        {
            entity.ToTable("agentregistrations");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => e.Status);
        });

        // Normalize all column names to lowercase to match existing PostgreSQL tables
        // and avoid mismatches between EF property casing and DB identifiers.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                property.SetColumnName(property.Name.ToLowerInvariant());
            }
        }
    }
}
