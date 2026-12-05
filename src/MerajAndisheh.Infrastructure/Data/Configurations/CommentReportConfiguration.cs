using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MerajAndisheh.Infrastructure.Data.Configurations;

public class CommentReportConfiguration : IEntityTypeConfiguration<CommentReport>
{
    public void Configure(EntityTypeBuilder<CommentReport> builder)
    {
        builder.ToTable("CommentReports");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Reason).HasMaxLength(300).IsRequired();

        builder.HasIndex(r => r.CommentId);
        builder.HasIndex(r => r.CreatedAt);

        // حذف نظر ← گزارش‌هایش هم می‌رود
        builder.HasOne<Comment>()
            .WithMany()
            .HasForeignKey(r => r.CommentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict (نه SetNull): مسیر ContentItem ← Comment ← CommentReport و AppUser ← CommentReport در SQL Server «چند مسیر Cascade» می‌شد.
        // خالی‌کردن UserId با حذف حساب را AccountDeletionService انجام می‌دهد.
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
