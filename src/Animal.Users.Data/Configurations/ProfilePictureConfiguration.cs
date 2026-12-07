using Animal.Users.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Animal.Users.Data.Configurations
{
    public class ProfilePictureConfiguration : IEntityTypeConfiguration<ProfilePicture>
    {
        public void Configure(EntityTypeBuilder<ProfilePicture> builder)
        {
            builder.ToTable("ProfilePictures");
            builder.HasKey(picture => picture.UserId);

            builder.Property(picture => picture.ContentType).IsRequired().HasMaxLength(100);
            builder.Property(picture => picture.Bytes).IsRequired();
            builder.Property(picture => picture.UpdatedAt).IsRequired();

            builder.HasOne<User>()
                .WithOne()
                .HasForeignKey<ProfilePicture>(picture => picture.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
