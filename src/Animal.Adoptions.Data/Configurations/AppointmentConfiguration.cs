using Animal.Adoptions.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Animal.Adoptions.Data.Configurations
{
    public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
    {
        public void Configure(EntityTypeBuilder<Appointment> builder)
        {
            builder.ToTable("Appointments");
            builder.HasKey(a => a.Id);

            builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);

            // UserId, PetId and ShelterId belong to other services: plain columns, no foreign keys (D3).
            builder.HasIndex(a => a.UserId);
            builder.HasIndex(a => new { a.ShelterId, a.AppointmentDate });
        }
    }
}
