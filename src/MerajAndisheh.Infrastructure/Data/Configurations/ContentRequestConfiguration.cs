using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MerajAndisheh.Infrastructure.Data.Configurations;

public class ContentRequestConfiguration : IEntityTypeConfiguration<ContentRequest>
{
    public void Configure(EntityTypeBuilder<ContentRequest> builder)
    {
        builder.ToTable("ContentRequests");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Title).HasMaxLength(150).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(2000).IsRequired();
        builder.Property(r => r.Link).HasMaxLength(1000);
        builder.Property(r => r.AdminNote).HasMaxLength(1000);

        // «درخواست‌های من»، شمارش درخواست‌های باز هر کاربر، و فهرست پنل بر اساس وضعیت
        builder.HasIndex(r => new { r.UserId, r.Status });
        builder.HasIndex(r => new { r.Status, r.CreatedAt });

        // Restrict (نه SetNull): مثل CommentReport، خالی‌کردن UserId با حذف حساب را AccountDeletionService انجام می‌دهد.
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // محتوا هرگز حذف واقعی نمی‌شود (بخش ۶.۷)؛ Restrict از حذف ناخواسته جلوگیری می‌کند
        builder.HasOne<ContentItem>()
            .WithMany()
            .HasForeignKey(r => r.LinkedContentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
