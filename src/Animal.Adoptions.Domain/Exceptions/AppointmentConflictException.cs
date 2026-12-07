namespace Animal.Adoptions.Domain.Exceptions
{
    public sealed class AppointmentConflictException(string message) : DomainException(message)
    {
    }
}
