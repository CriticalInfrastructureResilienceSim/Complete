using Cirs.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Cirs.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMember> WorkspaceMembers => Set<WorkspaceMember>();
    public DbSet<Town> Towns => Set<Town>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<FacilityType> FacilityTypes => Set<FacilityType>();
    public DbSet<FacilityTypeService> FacilityTypeServices => Set<FacilityTypeService>();
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<FacilityService> FacilityServices => Set<FacilityService>();

    public DbSet<Dependency> Dependencies => Set<Dependency>();
    public DbSet<PhysicalLink> PhysicalLinks => Set<PhysicalLink>();

    public DbSet<FacilityPosition> FacilityPositions => Set<FacilityPosition>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Table and column names are spelled out so they match docs/database/schema.sql exactly.
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(u => u.FullName).HasColumnName("full_name").HasMaxLength(100).IsRequired();
            entity.Property(u => u.Email).HasColumnName("email").HasMaxLength(150).IsRequired();
            entity.Property(u => u.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
            entity.Property(u => u.Role).HasColumnName("role").HasMaxLength(20).IsRequired();
            entity.Property(u => u.IsActive).HasColumnName("is_active");
            entity.Property(u => u.FailedLoginCount).HasColumnName("failed_login_count");
            entity.Property(u => u.LockoutEnd).HasColumnName("lockout_end").HasColumnType("datetime");
            entity.Property(u => u.LastLoginAt).HasColumnName("last_login_at").HasColumnType("datetime");
            entity.Property(u => u.CreatedAt).HasColumnName("created_at").HasColumnType("datetime");

            entity.HasIndex(u => u.Email).IsUnique().HasDatabaseName("uq_users_email");
        });

        modelBuilder.Entity<Workspace>().ToTable("workspaces");
        modelBuilder.Entity<WorkspaceMember>().ToTable("workspace_members").HasKey(m => new { m.WorkspaceId, m.UserId });
        modelBuilder.Entity<Town>().ToTable("towns");
        modelBuilder.Entity<Service>().ToTable("services");
        modelBuilder.Entity<FacilityType>().ToTable("facility_types");
        modelBuilder.Entity<FacilityTypeService>().ToTable("facility_type_services").HasKey(t => new { t.FacilityTypeId, t.ServiceId });
        modelBuilder.Entity<Facility>().ToTable("facilities").Property(f => f.Version).IsConcurrencyToken();
        modelBuilder.Entity<FacilityService>().ToTable("facility_services").HasKey(f => new { f.FacilityId, f.ServiceId });

        modelBuilder.Entity<Dependency>().ToTable("dependencies");
        modelBuilder.Entity<PhysicalLink>().ToTable("physical_links");

        modelBuilder.Entity<FacilityPosition>().ToTable("facility_positions").HasKey(p => p.FacilityId);

        // Column names follow the schema script: WorkspaceId becomes workspace_id.
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties())
                property.SetColumnName(ToSnakeCase(property.Name));
    }

    private static string ToSnakeCase(string name) =>
        string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? "_" + char.ToLower(c) : char.ToLower(c).ToString()));
}
