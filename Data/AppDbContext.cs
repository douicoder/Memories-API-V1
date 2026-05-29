using Microsoft.EntityFrameworkCore;
using WebApplication1.Domains;

namespace WebApplication1.Data;

public class AppDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Memory> Memories { get; set; }
    public DbSet<MemoryImage> MemoryImages { get; set; }
    public DbSet<Media> Media { get; set; }
    public DbSet<Letter> Letters { get; set; }
    public DbSet<Question> Questions { get; set; }
    public DbSet<CodesTable> CodesTable { get; set; }

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .ValueGeneratedNever();

            entity.Property(e => e.Username)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(e => e.PasswordHash)
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .IsRequired();

            entity.Property(e => e.IsEmailVerified)
                .IsRequired()
                .HasDefaultValue(false);

            entity.HasIndex(e => e.Email)
                .IsUnique();

            entity.HasIndex(e => e.Username)
                .IsUnique();
        });

        modelBuilder.Entity<CodesTable>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .ValueGeneratedNever();

            entity.Property(e => e.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(e => e.Code)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(e => e.Thing)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(e => e.ExpiryDateTime)
                .IsRequired();

            entity.HasIndex(e => e.Email);
            entity.HasIndex(e => e.ExpiryDateTime);
        });

        modelBuilder.Entity<Memory>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .ValueGeneratedNever();

            entity.Property(e => e.UserId)
                .IsRequired();

            entity.Property(e => e.ClientGeneratedId)
                .IsRequired();

            entity.Property(e => e.Title)
                .IsRequired()
                .HasMaxLength(120);

            entity.Property(e => e.Content)
                .IsRequired()
                .HasMaxLength(5000);

            entity.Property(e => e.Emoji)
                .IsRequired()
                .HasMaxLength(10);

            entity.Property(e => e.UserCreatedAt)
                .IsRequired();

            entity.Property(e => e.ServerCreatedAt)
                .IsRequired();

            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.UserCreatedAt);
            entity.HasIndex(e => e.Emoji);
            entity.HasIndex(e => e.ClientGeneratedId);

            // Note: Unique constraint on (ClientGeneratedId, UserId) will be applied separately
            // after ensuring all existing records have distinct ClientGeneratedIds
            // entity.HasIndex(e => new { e.ClientGeneratedId, e.UserId }).IsUnique();

            entity.HasMany(m => m.MediaFiles)
                .WithOne(mf => mf.Memory)
                .HasForeignKey(mf => mf.MemoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Media>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .ValueGeneratedNever();

            entity.Property(e => e.MemoryId)
                .IsRequired();

            entity.Property(e => e.ImageData)
                .IsRequired();

            entity.HasOne(m => m.Memory)
                .WithMany(mem => mem.MediaFiles)
                .HasForeignKey(m => m.MemoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Letter>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .ValueGeneratedNever();

            entity.Property(e => e.UserId)
                .IsRequired();

            entity.Property(e => e.ClientGeneratedId)
                .IsRequired();

            entity.Property(e => e.Title)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(e => e.Content)
                .IsRequired()
                .HasMaxLength(10000);

            entity.Property(e => e.UserCreatedAt)
                .IsRequired();

            entity.Property(e => e.ServerCreatedAt)
                .IsRequired();

            entity.Property(e => e.UnlockDate)
                .IsRequired();

            entity.Property(e => e.IsOpened)
                .IsRequired()
                .HasDefaultValue(false);

            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.UnlockDate);
            entity.HasIndex(e => e.ServerCreatedAt);
            entity.HasIndex(e => e.ClientGeneratedId);
        });

        modelBuilder.Entity<Question>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .ValueGeneratedNever();

            entity.Property(e => e.MemoryId)
                .IsRequired();

            entity.Property(e => e.Content)
                .IsRequired()
                .HasMaxLength(1000);

            entity.Property(e => e.Answer)
                .HasMaxLength(5000);

            entity.Property(e => e.IsAnswered)
                .IsRequired()
                .HasDefaultValue(false);

            entity.Property(e => e.CreatedAt)
                .IsRequired();

            entity.HasIndex(e => e.MemoryId);
            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => e.IsAnswered);

            entity.HasOne(q => q.Memory)
                .WithMany()
                .HasForeignKey(q => q.MemoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
