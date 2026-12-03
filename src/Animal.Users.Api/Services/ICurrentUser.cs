namespace Animal.Users.Api.Services
{
    public interface ICurrentUser
    {
        string Subject { get; }
        int UserId { get; }
    }
}
