using Microsoft.EntityFrameworkCore;
using trial.Models;

namespace trial.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

        public DbSet<User> Users {get; set;}

        public DbSet<Note> Notes {get; set;}

        public DbSet<NoteGroup> NoteGroups {get; set;} 

        public DbSet<PermissionPolicy> PermissionPolicies {get; set;}

        public DbSet<RefreshToken> RefreshTokens {get; set;}

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(u => u.Username).IsUnique();
                entity.HasIndex(u => u.Email).IsUnique();
            });

            modelBuilder.Entity<Note>(entity =>
            {
                entity.HasOne(n => n.CreatedBy)
                      .WithMany(u => u.Notes)
                      .HasForeignKey(n => n.CreatedByUserId)
                      .OnDelete(DeleteBehavior.Restrict); 
                // Deleting a group keeps its notes, they just become ungrouped.
                entity.HasOne(n => n.NoteGroup)
                      .WithMany(g => g.GroupNotes)
                      .HasForeignKey(n => n.GroupId)
                      .OnDelete(DeleteBehavior.SetNull);

            });
            modelBuilder.Entity<NoteGroup>(entity =>
            {
                // A user's own groups go with them.
                entity.HasOne(g => g.Owner)
                      .WithMany()
                      .HasForeignKey(g => g.OwnerId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
            modelBuilder.Entity<PermissionPolicy>(entity =>
            {
                entity.HasOne(p => p.User)
                      .WithMany(u => u.ReceivedPermissions)
                      .HasForeignKey(p => p.UserId)
                      .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(p => p.Note)
                      .WithMany(n => n.PermissionPolicies)
                      .HasForeignKey(p => p.NoteId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(p => new { p.UserId, p.NoteId })
                      .IsUnique();
            });
            modelBuilder.Entity<RefreshToken>(entity =>
            {
                entity.HasIndex(t => t.TokenHash).IsUnique();
                entity.HasOne(t => t.User)
                      .WithMany()
                      .HasForeignKey(t => t.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

        }
    }
}