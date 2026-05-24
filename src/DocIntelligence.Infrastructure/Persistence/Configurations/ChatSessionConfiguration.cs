using DocIntelligence.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocIntelligence.Infrastructure.Persistence.Configurations;

public class ChatSessionConfiguration : IEntityTypeConfiguration<ChatSession>
{
    public void Configure(EntityTypeBuilder<ChatSession> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Title).HasMaxLength(200);

        // DocumentIds is a computed projection — not a column
        builder.Ignore(s => s.DocumentIds);

        // One session → many ChatSessionDocument join rows
        builder.HasMany(s => s.SessionDocuments)
               .WithOne(sd => sd.Session)
               .HasForeignKey(sd => sd.ChatSessionId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
