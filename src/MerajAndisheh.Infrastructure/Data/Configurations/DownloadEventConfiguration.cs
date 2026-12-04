using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MerajAndisheh.Infrastructure.Data.Configurations;

public class DownloadEventConfiguration : IEntityTypeConfiguration<DownloadEvent>
{
    public void Configure(EntityTypeBuilder<DownloadEvent> builder)
    {
        builder.ToTable("DownloadEvents");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedOnAdd(); // bigint identity

        // آمار محتوا و بازه‌ی زمانی (داشبورد، مراحل ۱۹ و ۲۷)
        builder.HasIndex(e => new { e.ContentId, e.OccurredAt });
        builder.HasIndex(e => e.OccurredAt);

        // تاریخچه‌ی دانلودهای یک کاربر در پروفایل (مرحله‌ی ۱۵)
        builder.HasIndex(e => new { e.UserId, e.OccurredAt });

        // محتوا هرگز حذف واقعی نمی‌شود؛ پس Restrict
        builder.HasOne<ContentItem>()
            .WithMany()
            .HasForeignKey(e => e.ContentId)
            .OnDelete(DeleteBehavior.Restrict);

        // حذف فایل از محتوا نباید آمار را پاک یا مسدود کند
        builder.HasOne<ContentFile>()
            .WithMany()
            .HasForeignKey(e => e.FileId)
            .OnDelete(DeleteBehavior.SetNull);

        // حذف حساب (بخش ۶.۷): رویدادهای آمار با UserId = null می‌مانند
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<AgeGroup>()
            .WithMany()
            .HasForeignKey(e => e.AgeGroupId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
