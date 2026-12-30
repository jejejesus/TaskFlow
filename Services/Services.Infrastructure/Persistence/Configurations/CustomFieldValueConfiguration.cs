using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class CustomFieldValueConfiguration
    : IEntityTypeConfiguration<CustomFieldValue>
{
    public void Configure(EntityTypeBuilder<CustomFieldValue> builder)
    {
        builder.ToTable("CustomFieldValues", table => table.HasCheckConstraint(
            "CK_CustomFieldValues_OneValue",
            """num_nonnulls("Text", "Number", "Date", "Checked", "OptionId", "UserId") = 1"""));

        builder.HasKey(value => new
        {
            value.TaskId,
            value.FieldId
        });

        builder.Ignore(value => value.Content);

        builder.Property(value => value.Text)
            .HasMaxLength(CustomFieldValue.MaxLinkLength);

        builder.Property(value => value.Number)
            .HasPrecision(15, CustomFieldValue.NumberDecimals);

        builder.HasOne<TaskItem>()
            .WithMany()
            .HasForeignKey(value => value.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(value => value.Field)
            .WithMany()
            .HasForeignKey(value => value.FieldId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(value => value.Option)
            .WithMany()
            .HasForeignKey(value => value.OptionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(value => value.User)
            .WithMany()
            .HasForeignKey(value => value.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
