using MerajAndisheh.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MerajAndisheh.Infrastructure.Data.Configurations;

public class StaticPageConfiguration : IEntityTypeConfiguration<StaticPage>
{
    public void Configure(EntityTypeBuilder<StaticPage> builder)
    {
        builder.ToTable("StaticPages");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Slug).IsRequired().HasMaxLength(80);
        builder.HasIndex(p => p.Slug).IsUnique();
        builder.Property(p => p.Title).IsRequired().HasMaxLength(200);
        builder.Property(p => p.Body).IsRequired();
        builder.HasIndex(p => new { p.ShowInFooter, p.SortOrder });
    }
}
