using Microsoft.EntityFrameworkCore;
using SpecSync.Domain.Entities;
using Npgsql;

namespace SpecSync.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Document> Documents { get; set; }
    public DbSet<DocumentChunk> DocumentChunks { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Document>(entity =>
        {
            entity.ToTable("Documents");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FileName).IsRequired();
            entity.Property(e => e.UploadedAt).IsRequired();
            entity.HasMany(e => e.Chunks)
                  .WithOne(e => e.Document)
                  .HasForeignKey(e => e.DocumentId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DocumentChunk>(entity =>
        {
            entity.ToTable("DocumentChunks");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.ChunkIndex).IsRequired();
            entity.HasIndex(e => e.DocumentId);
            // Embedding stored as text array - converted to vector in SQL
            entity.Property(e => e.Embedding)
                  .HasConversion(
                      v => string.Join(",", v),
                      v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(float.Parse).ToArray());
        });
    }
}
