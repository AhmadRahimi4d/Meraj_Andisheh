using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MerajAndisheh.Infrastructure.Data.Configurations;

public class LikeConfiguration : IEntityTypeConfiguration<Like>
{
    public void Configure(EntityTypeBuilder<Like> builder)
    {
        builder.ToTable("Likes");
        builder.HasKey(l => new { l.UserId, l.ContentId });

        // شمارش لایک‌های یک محتوا
        builder.HasIndex(l => l.ContentId);

        // حذف حساب (بخش ۶.۷): لایک‌های کاربر پاک می‌شود
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ContentItem>()
            .WithMany()
            .HasForeignKey(l => l.ContentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
