using Animal.Adoptions.Domain.Entities;
using Animal.Adoptions.Domain.Enums;

namespace Animal.Adoptions.Data.Repositories
{
    // Add only stages the change. Nothing is written until IUnitOfWork.SaveChangesAsync is called.
    public interface IAdoptionRepository
    {
        // Tracked: the caller changes the status and then saves.
        Task<AdoptionApplication?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<List<AdoptionApplication>> GetForUserAsync(int userId, CancellationToken cancellationToken = default);
        Task<List<AdoptionApplication>> SearchAsync(AdoptionStatus? status, CancellationToken cancellationToken = default);
        Task<bool> HasPendingAsync(int userId, int petId, CancellationToken cancellationToken = default);

        // True once any application for the pet was approved: the pet is adopted as far as this service knows.
        Task<bool> HasApprovedForPetAsync(int petId, CancellationToken cancellationToken = default);

        // Tracked: used on approve to reject everyone else's pending application for the same pet.
        Task<List<AdoptionApplication>> GetOtherPendingForPetAsync(int petId, int exceptApplicationId, CancellationToken cancellationToken = default);

        void Add(AdoptionApplication application);
    }
}
