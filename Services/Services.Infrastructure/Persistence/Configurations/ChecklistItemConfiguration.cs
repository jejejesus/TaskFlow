using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class ChecklistItemConfiguration
    : IEntityTypeConfiguration<ChecklistItem>
{
    public void Configure(EntityTypeBuilder<ChecklistItem> builder)
    {
        builder.ToTable("TaskChecklistItems");

        builder.HasKey(item => item.Id);

        builder.Property(item => item.Id)
            .ValueGeneratedNever();

        builder.Property(item => item.Text)
            .HasMaxLength(ChecklistItem.MaxTextLength)
            .IsRequired();

        builder.HasIndex(item => item.ChecklistId);
    }
}
