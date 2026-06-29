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
    public DbSet<PropertyAgentAssignment> PropertyAgentAssignments => Set<PropertyAgentAssignment>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<UserAuthToken> UserAuthTokens => Set<UserAuthToken>();
    public DbSet<UserMobileOtp> UserMobileOtps => Set<UserMobileOtp>();
    public DbSet<EmailOtp> EmailOtps => Set<EmailOtp>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<UserWatchlistItem> UserWatchlist => Set<UserWatchlistItem>();
    public DbSet<RecentlyViewedProperty> RecentlyViewedProperties => Set<RecentlyViewedProperty>();
    public DbSet<PropertyEnquiry> PropertyEnquiries => Set<PropertyEnquiry>();
    public DbSet<SiteVisitRequest> SiteVisitRequests => Set<SiteVisitRequest>();
    public DbSet<PropertyComparison> PropertyComparisons => Set<PropertyComparison>();
    public DbSet<SecurityAuditLog> SecurityAuditLogs => Set<SecurityAuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<PostAdSubmission>(entity =>
        {
            // Use lowercase table name to match PostgreSQL unquoted identifier behavior
            entity.ToTable("postadsubmissions");
            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.UserId);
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
            entity.Property(e => e.ReviewComment).HasMaxLength(1000);
            entity.Property(e => e.Amenities).HasMaxLength(1000);
            entity.HasIndex(e => e.AssignedAgentId);
            entity.HasOne(e => e.AssignedAgent)
                .WithMany(e => e.AssignedProperties)
                .HasForeignKey(e => e.AssignedAgentId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasMany(e => e.AgentAssignments)
                .WithOne(e => e.Property)
                .HasForeignKey(e => e.PropertyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PropertyAgentAssignment>(entity =>
        {
            entity.ToTable("property_agent_assignments");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.PropertyId);
            entity.HasIndex(e => e.AgentRegistrationId);
            entity.HasIndex(e => new { e.PropertyId, e.AgentRegistrationId }).IsUnique();
            entity.HasOne(e => e.AgentRegistration)
                .WithMany(e => e.PropertyAssignments)
                .HasForeignKey(e => e.AgentRegistrationId)
                .OnDelete(DeleteBehavior.Cascade);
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
            entity.HasIndex(e => e.UserId);
        });

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.MobileNumber).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.MobileNumber).IsRequired().HasMaxLength(30);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(250);
            entity.Property(e => e.PasswordHash).IsRequired();
        });

        modelBuilder.Entity<UserAuthToken>(entity =>
        {
            entity.ToTable("user_auth_tokens");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.RefreshTokenHash).IsUnique();
            entity.HasIndex(e => e.AccessTokenId);
        });

        modelBuilder.Entity<UserMobileOtp>(entity =>
        {
            entity.ToTable("user_mobile_otps");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.ExpiresAt);
        });

        modelBuilder.Entity<EmailOtp>(entity =>
        {
            entity.ToTable("email_otps");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Email);
            entity.HasIndex(e => e.ExpiresAt);
            entity.HasIndex(e => e.Purpose);
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("user_roles");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.UserId, e.RoleName }).IsUnique();
        });

        modelBuilder.Entity<UserWatchlistItem>(entity =>
        {
            entity.ToTable("user_watchlist");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.UserId, e.PropertyId }).IsUnique();
        });

        modelBuilder.Entity<RecentlyViewedProperty>(entity =>
        {
            entity.ToTable("recently_viewed_properties");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.UserId, e.PropertyId }).IsUnique();
            entity.HasIndex(e => e.ViewedAt);
        });

        modelBuilder.Entity<PropertyEnquiry>(entity =>
        {
            entity.ToTable("property_enquiries");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.PropertyId);
            entity.HasIndex(e => e.AssignedAgentId);
            entity.HasIndex(e => e.Status);
            entity.HasOne(e => e.AssignedAgent).WithMany().HasForeignKey(e => e.AssignedAgentId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SiteVisitRequest>(entity =>
        {
            entity.ToTable("site_visit_requests");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.PropertyId);
            entity.HasIndex(e => e.AssignedAgentId);
            entity.HasIndex(e => e.Status);
            entity.HasOne(e => e.AssignedAgent).WithMany().HasForeignKey(e => e.AssignedAgentId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PropertyComparison>(entity =>
        {
            entity.ToTable("property_comparisons");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
        });

        modelBuilder.Entity<SecurityAuditLog>(entity =>
        {
            entity.ToTable("security_audit_logs");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.EventType);
            entity.HasIndex(e => e.CreatedAt);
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
