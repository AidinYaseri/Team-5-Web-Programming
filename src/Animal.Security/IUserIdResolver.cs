namespace Animal.Security
{
    // Turns the token's subject into the local Users.Id, or null when that user has no profile yet.
    public interface IUserIdResolver
    {
        Task<int?> FindUserIdAsync(string subject, CancellationToken cancellationToken);
    }
}
