using Animal.Contracts;
using Animal.Catalog.Data.Repositories;
using Animal.Catalog.Domain.Entities;
using Animal.Catalog.Domain.Exceptions;
using Animal.Catalog.Domain.Queries;
using Animal.Catalog.Domain.Services;
using Animal.Catalog.Api.Authorization;
using Animal.Catalog.Api.Clients;
using Animal.Catalog.Api.Mapping;

namespace Animal.Catalog.Api.Services
{
    public class PetService : IPetService
    {
        private readonly IPetRepository _pets;
        private readonly IShelterRepository _shelters;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAdoptionsClient _adoptions;
        private readonly ICallerAccessToken _callerToken;

        public PetService(
            IPetRepository pets,
            IShelterRepository shelters,
            IUnitOfWork unitOfWork,
            IAdoptionsClient adoptions,
            ICallerAccessToken callerToken)
        {
            _pets = pets;
            _shelters = shelters;
            _unitOfWork = unitOfWork;
            _adoptions = adoptions;
            _callerToken = callerToken;
        }

        public async Task<List<PetResponse>> SearchPetsAsync(PetSearchQuery query, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(query);

            var criteria = new PetSearchCriteria
            {
                Species = query.Species,
                MaxAge = query.MaxAge,
                AvailableOnly = query.AvailableOnly
            };

            var pets = await _pets.SearchAsync(criteria, cancellationToken);
            return pets.Select(pet => pet.ToResponse()).ToList();
        }

        public async Task<PetResponse> GetPetAsync(int id, CancellationToken cancellationToken = default)
        {
            var pet = await FindPetAsync(id, cancellationToken);
            return pet.ToResponse();
        }

        public async Task<PetResponse> CreatePetAsync(CreatePetRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var pet = new Pet
            {
                Name = request.Name.Trim(),
                Species = request.Species.Trim(),
                Breed = request.Breed?.Trim() ?? string.Empty,
                Age = request.Age,
                IsAvailable = request.IsAvailable,
                ShelterId = request.ShelterId
            };

            await EnsureValidAsync(pet, cancellationToken);

            _pets.Add(pet);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return pet.ToResponse();
        }

        public async Task UpdatePetAsync(int id, UpdatePetRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var pet = await FindPetAsync(id, cancellationToken);

            pet.Name = request.Name.Trim();
            pet.Species = request.Species.Trim();
            pet.Breed = request.Breed?.Trim() ?? string.Empty;
            pet.Age = request.Age;
            pet.IsAvailable = request.IsAvailable;
            pet.ShelterId = request.ShelterId;

            await EnsureValidAsync(pet, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        public async Task DeletePetAsync(int id, CancellationToken cancellationToken = default)
        {
            var pet = await FindPetAsync(id, cancellationToken);

            // Adoption applications live in the Adoptions service (D3), so it is asked with the staff member's own token
            // (D4). If Adoptions fails, the delete fails too (503 or 500) and the pet is kept.
            var accessToken = _callerToken.Value
                ?? throw new InvalidOperationException("Deleting a pet needs the caller's access token.");
            PetRules.EnsureCanDelete(id, await _adoptions.HasPendingApplicationAsync(id, accessToken, cancellationToken));

            _pets.Remove(pet);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        private async Task<Pet> FindPetAsync(int id, CancellationToken cancellationToken)
        {
            return await _pets.GetByIdAsync(id, cancellationToken)
                ?? throw new EntityNotFoundException(nameof(Pet), id);
        }

        // Domain rules first (pure, no database), then the check that needs the database.
        private async Task EnsureValidAsync(Pet pet, CancellationToken cancellationToken)
        {
            PetRules.EnsureValid(pet);

            if (!await _shelters.ExistsAsync(pet.ShelterId, cancellationToken))
            {
                throw new EntityNotFoundException(nameof(Shelter), pet.ShelterId);
            }
        }
    }
}
