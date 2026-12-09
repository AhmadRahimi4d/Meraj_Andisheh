using MerajAndisheh.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MerajAndisheh.Infrastructure.Data.Configurations;

public class HomeShelfConfiguration : IEntityTypeConfiguration<HomeShelf>
{
    public void Configure(EntityTypeBuilder<HomeShelf> builder)
    {
        builder.ToTable("HomeShelves");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Title).IsRequired().HasMaxLength(150);
        builder.HasIndex(s => new { s.IsVisible, s.SortOrder });

        // با حذف موضوع، قفسه‌ی ByTopic بدون موضوع می‌ماند و در صفحه‌ی اصلی نمایش داده نمی‌شود
        builder.HasOne<Topic>()
            .WithMany()
            .HasForeignKey(s => s.TopicId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
