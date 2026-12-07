using Animal.Adoptions.Data.Context;
using Animal.Adoptions.Domain.Entities;
using Animal.Adoptions.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Animal.Adoptions.Data.Repositories
{
    public class AdoptionRepository(AdoptionsDbContext context) : IAdoptionRepository
    {
        public Task<AdoptionApplication?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            context.AdoptionApplications.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        // Newest first, so adopters see their latest application at the top.
        public Task<List<AdoptionApplication>> GetForUserAsync(int userId, CancellationToken cancellationToken = default) =>
            context.AdoptionApplications.AsNoTracking()
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.ApplicationDate).ThenByDescending(a => a.Id)
                .ToListAsync(cancellationToken);

        // Oldest first, so reviewers handle applications in the order they arrived.
        public Task<List<AdoptionApplication>> SearchAsync(AdoptionStatus? status, CancellationToken cancellationToken = default)
        {
            IQueryable<AdoptionApplication> query = context.AdoptionApplications.AsNoTracking();
            if (status.HasValue)
            {
                query = query.Where(a => a.Status == status.Value);
            }

            return query.OrderBy(a => a.ApplicationDate).ThenBy(a => a.Id).ToListAsync(cancellationToken);
        }

        public Task<bool> HasPendingAsync(int userId, int petId, CancellationToken cancellationToken = default) =>
            context.AdoptionApplications.AsNoTracking()
                .AnyAsync(a => a.UserId == userId && a.PetId == petId && a.Status == AdoptionStatus.Pending, cancellationToken);

        public Task<bool> HasApprovedForPetAsync(int petId, CancellationToken cancellationToken = default) =>
            context.AdoptionApplications.AsNoTracking()
                .AnyAsync(a => a.PetId == petId && a.Status == AdoptionStatus.Approved, cancellationToken);

        public Task<List<AdoptionApplication>> GetOtherPendingForPetAsync(int petId, int exceptApplicationId, CancellationToken cancellationToken = default) =>
            context.AdoptionApplications
                .Where(a => a.PetId == petId && a.Id != exceptApplicationId && a.Status == AdoptionStatus.Pending)
                .ToListAsync(cancellationToken);

        public void Add(AdoptionApplication application)
        {
            ArgumentNullException.ThrowIfNull(application);
            context.AdoptionApplications.Add(application);
        }
    }
}
