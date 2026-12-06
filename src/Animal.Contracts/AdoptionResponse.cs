namespace Animal.Contracts
{
    // Status is sent as text ("Pending", "Approved", "Rejected"), like appointments.
    public record AdoptionResponse(int Id, int PetId, string PetName, int UserId, string Status, DateTime ApplicationDate);
}
