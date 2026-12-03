using Animal.Users.Domain.Entities;

namespace Animal.Users.Api.Contracts
{
    public sealed record UserResponse(int Id, string Name, string Email, string PhoneNumber, bool HasPicture)
    {
        public static UserResponse FromUser(User user, bool hasPicture) =>
            new(user.Id, user.Name, user.Email, user.PhoneNumber, hasPicture);
    }
}
