using DocIntelligence.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocIntelligence.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Document>            Documents            => Set<Document>();
    public DbSet<DocumentChunk>       DocumentChunks       => Set<DocumentChunk>();
    public DbSet<ChatSession>         ChatSessions         => Set<ChatSession>();
    public DbSet<ChatSessionDocument> ChatSessionDocuments => Set<ChatSessionDocument>();
    public DbSet<ChatMessage>         ChatMessages         => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
