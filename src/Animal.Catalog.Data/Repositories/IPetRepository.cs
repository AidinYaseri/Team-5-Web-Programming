using Animal.Catalog.Domain.Entities;
using Animal.Catalog.Domain.Queries;

namespace Animal.Catalog.Data.Repositories
{
    // Add and Remove only stage the change. Nothing is written until IUnitOfWork.SaveChangesAsync is called.
    public interface IPetRepository : IGenericRepository<Pet>
    {
        Task<Pet?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<List<Pet>> SearchAsync(PetSearchCriteria criteria, CancellationToken cancellationToken = default);
    }
}
