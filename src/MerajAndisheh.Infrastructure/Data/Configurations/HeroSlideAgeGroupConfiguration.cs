using MerajAndisheh.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MerajAndisheh.Infrastructure.Data.Configurations;

public class HeroSlideAgeGroupConfiguration : IEntityTypeConfiguration<HeroSlideAgeGroup>
{
    public void Configure(EntityTypeBuilder<HeroSlideAgeGroup> builder)
    {
        builder.ToTable("HeroSlideAgeGroups");
        builder.HasKey(g => new { g.HeroSlideId, g.AgeGroupId });

        // با حذف اسلاید، ردیف‌های رده‌هایش هم پاک می‌شود
        builder.HasOne<HeroSlide>()
            .WithMany(s => s.AgeGroups)
            .HasForeignKey(g => g.HeroSlideId)
            .OnDelete(DeleteBehavior.Cascade);

        // رده‌ی سنی هرگز حذف واقعی نمی‌شود (فقط غیرفعال)؛ Restrict از مسیرهای آبشاری چندگانه‌ی SQL Server هم جلوگیری می‌کند
        builder.HasOne<AgeGroup>()
            .WithMany()
            .HasForeignKey(g => g.AgeGroupId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
