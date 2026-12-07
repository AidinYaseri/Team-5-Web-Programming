using Animal.Catalog.Domain.Entities;
using Animal.Contracts;

namespace Animal.Catalog.Api.Mapping
{
    // Domain entity -> response DTO. Kept in the service, not in Animal.Contracts, so the shared contracts
    // never depend on a service's Domain project (Milestone 5, D2).
    public static class ResponseMappings
    {
        public static PetResponse ToResponse(this Pet pet) =>
            new(pet.Id, pet.Name, pet.Species, pet.Breed, pet.Age, pet.IsAvailable, pet.ShelterId);

        public static ShelterResponse ToResponse(this Shelter shelter) =>
            new(shelter.Id, shelter.Name, shelter.Address, shelter.PhoneNumber, shelter.Email);
    }
}
