using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MerajAndisheh.Infrastructure.Data.Configurations;

public class BookmarkConfiguration : IEntityTypeConfiguration<Bookmark>
{
    public void Configure(EntityTypeBuilder<Bookmark> builder)
    {
        builder.ToTable("Bookmarks");
        builder.HasKey(b => new { b.UserId, b.ContentId });

        // فهرست علاقه‌مندی‌های یک کاربر، تازه‌ترین اول
        builder.HasIndex(b => new { b.UserId, b.CreatedAt });

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ContentItem>()
            .WithMany()
            .HasForeignKey(b => b.ContentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
