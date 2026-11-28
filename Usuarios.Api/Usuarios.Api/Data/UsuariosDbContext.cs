using Microsoft.EntityFrameworkCore;
using Usuarios.Api.Models;

namespace Usuarios.Api.Data;

public class UsuariosDbContext : DbContext
{
    public UsuariosDbContext(DbContextOptions<UsuariosDbContext> options) : base(options) { }

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<ProfileChangeHistory> ProfileChangeHistories => Set<ProfileChangeHistory>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UsuarioId).IsUnique();
        });

        builder.Entity<ProfileChangeHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.UserProfile)
                  .WithMany(p => p.ChangeHistory)
                  .HasForeignKey(e => e.UserProfileId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}