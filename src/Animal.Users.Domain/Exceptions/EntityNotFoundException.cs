namespace Animal.Users.Domain.Exceptions
{
    public class EntityNotFoundException : DomainException
    {
        public EntityNotFoundException(string entityName, int id)
            : base($"{entityName} {id} was not found.")
        {
            EntityName = entityName;
            Id = id;
        }

        public EntityNotFoundException(string entityName, string message)
            : base(message)
        {
            EntityName = entityName;
        }

        public string EntityName { get; }
        public int? Id { get; }
    }
}
