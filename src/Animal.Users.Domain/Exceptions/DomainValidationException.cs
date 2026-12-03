namespace Animal.Users.Domain.Exceptions
{
    public class DomainValidationException : DomainException
    {
        public DomainValidationException(IReadOnlyList<string> errors)
            : base("One or more business rules were broken: " + string.Join(" ", errors))
        {
            Errors = errors;
        }

        public DomainValidationException(string error) : this([error])
        {
        }

        public IReadOnlyList<string> Errors { get; }
    }
}
