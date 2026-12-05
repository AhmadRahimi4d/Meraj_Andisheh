using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MerajAndisheh.Infrastructure.Data.Configurations;

public class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.ToTable("Comments");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Body).HasMaxLength(1000).IsRequired();

        // فهرست نظرهای یک محتوا، صف تأیید، و شمارش «نظر در ساعت» هر کاربر
        builder.HasIndex(c => new { c.ContentId, c.Status, c.CreatedAt });
        builder.HasIndex(c => new { c.Status, c.CreatedAt });
        builder.HasIndex(c => new { c.UserId, c.CreatedAt });

        builder.HasOne<ContentItem>()
            .WithMany()
            .HasForeignKey(c => c.ContentId)
            .OnDelete(DeleteBehavior.Cascade);

        // حذف حساب (بخش ۶.۷): نظر می‌ماند با نام «کاربر حذف‌شده»
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<AgeGroup>()
            .WithMany()
            .HasForeignKey(c => c.AuthorAgeGroupId)
            .OnDelete(DeleteBehavior.Restrict);

        // ModeratedById عمداً کلید خارجی ندارد: دو مسیر SetNull از AppUser به یک جدول در SQL Server مجاز نیست
    }
}
