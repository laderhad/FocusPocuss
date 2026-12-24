using FocusPocuss.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FocusPocuss.Infrastructure.Data.Configurations;

public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.Property(t => t.UserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(t => t.OriginalInput)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(t => t.NextAction).HasMaxLength(TaskItem.MaximumNextActionLength);
        builder.Property(t => t.ResumeNote).HasMaxLength(TaskItem.MaximumResumeNoteLength);
        builder.Property(t => t.WorkUrl).HasMaxLength(TaskItem.MaximumWorkUrlLength);
        builder.Property(t => t.Revision).IsConcurrencyToken();

        builder.HasIndex(t => new { t.UserId, t.Created });
    }
}
