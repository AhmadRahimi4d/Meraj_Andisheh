using MerajAndisheh.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MerajAndisheh.Infrastructure.Data.Configurations;

public class BlockedWordConfiguration : IEntityTypeConfiguration<BlockedWord>
{
    public void Configure(EntityTypeBuilder<BlockedWord> builder)
    {
        builder.ToTable("BlockedWords");
        builder.HasKey(w => w.Id);
        builder.Property(w => w.Word).HasMaxLength(100).IsRequired();
        builder.HasIndex(w => w.Word).IsUnique();
    }
}
