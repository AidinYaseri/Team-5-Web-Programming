namespace Animal.Contracts
{
    public record AppointmentResponse(int Id, int PetId, int ShelterId, DateTime AppointmentDate, string Status);
}
