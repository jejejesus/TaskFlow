using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class CustomFieldOptionConfiguration
    : IEntityTypeConfiguration<CustomFieldOption>
{
    public void Configure(EntityTypeBuilder<CustomFieldOption> builder)
    {
        builder.ToTable("CustomFieldOptions");

        builder.HasKey(option => option.Id);

        builder.Property(option => option.Id)
            .ValueGeneratedNever();

        // Sin índice único: al intercambiar dos nombres se repetirían por un momento.
        builder.Property(option => option.Name)
            .HasMaxLength(CustomFieldOption.MaxNameLength)
            .IsRequired();
    }
}
