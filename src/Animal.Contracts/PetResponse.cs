namespace Animal.Contracts
{
    public record PetResponse(int Id, string Name, string Species, string Breed, int Age, bool IsAvailable, int ShelterId);
}
