namespace Animal.Contracts
{
    /// <summary>Represents the authenticated user's profile.</summary>
    public sealed record UserResponse(int Id, string Name, string Email, string PhoneNumber, bool HasPicture);
}
