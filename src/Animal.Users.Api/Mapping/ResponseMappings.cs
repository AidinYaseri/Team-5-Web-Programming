using Animal.Contracts;
using Animal.Users.Domain.Entities;

namespace Animal.Users.Api.Mapping
{
    // Domain entity -> response DTO. Kept in the service, not in Animal.Contracts, so the shared contracts
    // never depend on a service's Domain project (Milestone 5, D2).
    public static class ResponseMappings
    {
        public static UserResponse ToResponse(this User user, bool hasPicture) =>
            new(user.Id, user.Name, user.Email, user.PhoneNumber, hasPicture);
    }
}
