using Animal.Adoptions.Api.Clients;
using Animal.Adoptions.Api.Contracts;
using Animal.Adoptions.Api.Mapping;
using Animal.Adoptions.Data.Repositories;
using Animal.Adoptions.Domain.Entities;
using Animal.Adoptions.Domain.Enums;
using Animal.Adoptions.Domain.Exceptions;
using Animal.Adoptions.Domain.Models;
using Animal.Adoptions.Domain.Services;
using Animal.Contracts;

namespace Animal.Adoptions.Api.Services
{
    // The pet comes from the Catalog service (D4). Every Catalog call happens before anything is staged,
    // so if Catalog is down or slow the request fails (503/500) with nothing saved.
    public sealed class AdoptionService(
        IAdoptionRepository adoptions,
        ICatalogClient catalog,
        INotificationService notifications,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider) : IAdoptionService
    {
        public async Task<AdoptionResponse> ApplyAsync(int userId, CreateAdoptionRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (userId <= 0)
            {
                throw new DomainValidationException("A valid user is required to apply for a pet.");
            }

            var pet = await GetPetAsync(request.PetId, cancellationToken);

            AdoptionRules.EnsureCanApply(pet, await adoptions.HasApprovedForPetAsync(pet.Id, cancellationToken));
            AdoptionRules.EnsureNotAlreadyApplied(await adoptions.HasPendingAsync(userId, pet.Id, cancellationToken));

            var application = new AdoptionApplication
            {
                UserId = userId,
                PetId = pet.Id,
                PetName = pet.Name,
                Status = AdoptionStatus.Pending,
                ApplicationDate = timeProvider.GetUtcNow().UtcDateTime
            };

            adoptions.Add(application);
            await notifications.CreateAsync(userId, $"We received your application to adopt {pet.Name}.", cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return application.ToResponse();
        }

        public async Task<List<AdoptionResponse>> GetMineAsync(int userId, CancellationToken cancellationToken = default)
        {
            var results = await adoptions.GetForUserAsync(userId, cancellationToken);
            return results.Select(application => application.ToResponse()).ToList();
        }

        public async Task<AdoptionResponse> GetAsync(int id, int? requesterUserId, bool requesterCanReview, CancellationToken cancellationToken = default)
        {
            var application = await adoptions.GetByIdAsync(id, cancellationToken);

            // Someone else's application reads as "not found", so its existence isn't revealed.
            if (application is null || (!requesterCanReview && application.UserId != requesterUserId))
            {
                throw new EntityNotFoundException(nameof(AdoptionApplication), id);
            }

            return application.ToResponse();
        }

        public async Task<List<AdoptionResponse>> SearchAsync(AdoptionQuery query, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(query);

            var results = await adoptions.SearchAsync(query.Status, cancellationToken);
            return results.Select(application => application.ToResponse()).ToList();
        }

        // Approve one application, reject every other pending one for the same pet, notify each applicant,
        // and save it all in one SaveChangesAsync so it either all happens or none of it does.
        // Catalog is asked first, so a pet it has since removed or marked unavailable can't be approved.
        public async Task ApproveAsync(int id, CancellationToken cancellationToken = default)
        {
            var application = await FindAsync(id, cancellationToken);
            var pet = await GetPetAsync(application.PetId, cancellationToken);

            AdoptionRules.Approve(application, pet, await adoptions.HasApprovedForPetAsync(pet.Id, cancellationToken));
            await notifications.CreateAsync(application.UserId, $"Your application to adopt {pet.Name} was approved.", cancellationToken);

            var others = await adoptions.GetOtherPendingForPetAsync(pet.Id, application.Id, cancellationToken);
            foreach (var other in others)
            {
                AdoptionRules.Reject(other);
                await notifications.CreateAsync(other.UserId, $"Your application to adopt {pet.Name} was not accepted because the pet was adopted.", cancellationToken);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        // No Catalog call: the pet's name was kept with the application, so rejecting works even if Catalog is down.
        public async Task RejectAsync(int id, CancellationToken cancellationToken = default)
        {
            var application = await FindAsync(id, cancellationToken);

            AdoptionRules.Reject(application);
            await notifications.CreateAsync(application.UserId, $"Your application to adopt {PetNameOf(application)} was not accepted.", cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        private async Task<CatalogPet> GetPetAsync(int petId, CancellationToken cancellationToken)
        {
            var pet = await catalog.GetPetAsync(petId, cancellationToken)
                ?? throw new EntityNotFoundException("Pet", petId);
            return pet.ToCatalogPet();
        }

        private async Task<AdoptionApplication> FindAsync(int id, CancellationToken cancellationToken)
        {
            return await adoptions.GetByIdAsync(id, cancellationToken)
                ?? throw new EntityNotFoundException(nameof(AdoptionApplication), id);
        }

        private static string PetNameOf(AdoptionApplication application) =>
            string.IsNullOrWhiteSpace(application.PetName) ? "this pet" : application.PetName;
    }
}
