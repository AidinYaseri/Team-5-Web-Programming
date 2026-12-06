using Animal.Adoptions.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Animal.Adoptions.Data.Configurations
{
    public class AdoptionApplicationConfiguration : IEntityTypeConfiguration<AdoptionApplication>
    {
        public void Configure(EntityTypeBuilder<AdoptionApplication> builder)
        {
            builder.ToTable("AdoptionApplications");
            builder.HasKey(a => a.Id);

            // Stored as text ("Pending") so the table is readable and adding an enum value doesn't shift numbers.
            builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);

            // Same limit as the pet's name in Catalog.
            builder.Property(a => a.PetName).IsRequired().HasMaxLength(100);

            // UserId and PetId point at rows in the Users and Catalog services, so they are plain indexed columns,
            // not foreign keys (D3).
            builder.HasIndex(a => a.UserId);
            builder.HasIndex(a => new { a.PetId, a.Status });
        }
    }
}
