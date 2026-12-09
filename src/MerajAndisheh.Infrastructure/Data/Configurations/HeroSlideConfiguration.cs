using MerajAndisheh.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MerajAndisheh.Infrastructure.Data.Configurations;

public class HeroSlideConfiguration : IEntityTypeConfiguration<HeroSlide>
{
    public void Configure(EntityTypeBuilder<HeroSlide> builder)
    {
        builder.ToTable("HeroSlides");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Title).IsRequired().HasMaxLength(200);
        builder.Property(s => s.Subtitle).HasMaxLength(300);
        builder.Property(s => s.ImageKey).IsRequired().HasMaxLength(500);
        builder.Property(s => s.LinkUrl).HasMaxLength(500);

        // نمایش اسلایدر: فعال‌ها به ترتیب
        builder.HasIndex(s => new { s.IsActive, s.SortOrder });

        // رده‌ی سنی هرگز حذف واقعی نمی‌شود (فقط غیرفعال)؛ اگر شد، اسلاید برای همه نمایش داده می‌شود
        builder.HasOne<AgeGroup>()
            .WithMany()
            .HasForeignKey(s => s.AgeGroupId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
