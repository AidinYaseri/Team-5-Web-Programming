using Animal.Users.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Animal.Users.Data.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("Users");
            builder.HasKey(user => user.Id);

            builder.Property(user => user.ExternalId).IsRequired().HasMaxLength(255);
            builder.Property(user => user.Name).IsRequired().HasMaxLength(100);
            builder.Property(user => user.Email).IsRequired().HasMaxLength(254);
            builder.Property(user => user.PhoneNumber).IsRequired().HasMaxLength(20);

            builder.HasIndex(user => user.ExternalId).IsUnique();
            builder.HasIndex(user => user.Email).IsUnique();
        }
    }
}
