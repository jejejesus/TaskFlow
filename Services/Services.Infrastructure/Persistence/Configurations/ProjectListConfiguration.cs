using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class ProjectListConfiguration
    : IEntityTypeConfiguration<ProjectList>
{
    public void Configure(EntityTypeBuilder<ProjectList> builder)
    {
        builder.ToTable("ProjectLists");

        builder.HasKey(list => list.Id);

        builder.Property(list => list.Id)
            .ValueGeneratedNever();

        builder.Property(list => list.Name)
            .HasMaxLength(ProjectList.MaxNameLength)
            .IsRequired();

        builder.Property(list => list.NormalizedName)
            .HasMaxLength(ProjectList.MaxNameLength)
            .IsRequired();

        builder.HasIndex(list => new
        {
            list.ProjectId,
            list.NormalizedName
        }).IsUnique();

        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(list => list.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
