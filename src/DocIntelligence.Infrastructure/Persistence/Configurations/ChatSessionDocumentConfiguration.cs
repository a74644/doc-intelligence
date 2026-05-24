using DocIntelligence.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocIntelligence.Infrastructure.Persistence.Configurations;

public class ChatSessionDocumentConfiguration : IEntityTypeConfiguration<ChatSessionDocument>
{
    public void Configure(EntityTypeBuilder<ChatSessionDocument> builder)
    {
        builder.ToTable("ChatSessionDocuments");

        // Composite PK — one row per (session, document) pair
        builder.HasKey(sd => new { sd.ChatSessionId, sd.DocumentId });

        // FK → Documents (restrict so deleting a doc doesn't silently remove sessions)
        builder.HasOne(sd => sd.Document)
               .WithMany()
               .HasForeignKey(sd => sd.DocumentId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
