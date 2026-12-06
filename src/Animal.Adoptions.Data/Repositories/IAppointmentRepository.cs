using Animal.Adoptions.Domain.Entities;

namespace Animal.Adoptions.Data.Repositories
{
    // The pet's shelter used to come from a join on Pets. Pets live in Catalog now, so the service asks Catalog.
    public interface IAppointmentRepository
    {
        Task<IReadOnlyList<Appointment>> GetForUserAsync(int userId, CancellationToken cancellationToken = default);
        Task<Appointment?> GetForUserAsync(int userId, int appointmentId, CancellationToken cancellationToken = default);
        Task<bool> IsSlotTakenAsync(int shelterId, DateTime appointmentDate, CancellationToken cancellationToken = default);
        void Add(Appointment appointment);
    }
}
