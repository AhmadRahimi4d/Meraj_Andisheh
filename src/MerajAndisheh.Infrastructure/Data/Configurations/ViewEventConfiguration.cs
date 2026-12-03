using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MerajAndisheh.Infrastructure.Data.Configurations;

public class ViewEventConfiguration : IEntityTypeConfiguration<ViewEvent>
{
    public void Configure(EntityTypeBuilder<ViewEvent> builder)
    {
        builder.ToTable("ViewEvents");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedOnAdd(); // bigint identity

        // قاعده‌ی ۳۰ دقیقه: «آخرین بازدید شمرده‌شده‌ی این بازدیدکننده برای این محتوا»
        builder.HasIndex(e => new { e.ContentId, e.VisitorId, e.OccurredAt });
        builder.HasIndex(e => new { e.ContentId, e.UserId, e.OccurredAt });

        // آمار بازه‌ی زمانی (داشبورد، برترین‌های هفته)
        builder.HasIndex(e => e.OccurredAt);

        // محتوا هرگز حذف واقعی نمی‌شود؛ پس Restrict
        builder.HasOne<ContentItem>()
            .WithMany()
            .HasForeignKey(e => e.ContentId)
            .OnDelete(DeleteBehavior.Restrict);

        // حذف حساب (بخش ۶.۷): رویدادهای آمار با UserId = null می‌مانند
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<AgeGroup>()
            .WithMany()
            .HasForeignKey(e => e.AgeGroupId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Topic>()
            .WithMany()
            .HasForeignKey(e => e.PrimaryTopicId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
