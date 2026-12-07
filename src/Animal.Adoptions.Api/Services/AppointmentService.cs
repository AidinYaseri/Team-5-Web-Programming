using Animal.Adoptions.Api.Clients;
using Animal.Adoptions.Api.Mapping;
using Animal.Adoptions.Data.Repositories;
using Animal.Adoptions.Domain.Entities;
using Animal.Adoptions.Domain.Exceptions;
using Animal.Adoptions.Domain.Services;
using Animal.Contracts;

namespace Animal.Adoptions.Api.Services
{
    public sealed class AppointmentService(
        IAppointmentRepository appointments,
        ICatalogClient catalog,
        INotificationService notifications,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider) : IAppointmentService
    {
        public async Task<IReadOnlyList<AppointmentResponse>> GetForUserAsync(int userId, CancellationToken cancellationToken = default)
        {
            var results = await appointments.GetForUserAsync(userId, cancellationToken);
            return results.Select(appointment => appointment.ToResponse()).ToList();
        }

        public async Task<AppointmentResponse> CreateAsync(int userId, CreateAppointmentRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (userId <= 0)
            {
                throw new DomainValidationException("A valid user is required to book an appointment.");
            }

            // The pet's shelter comes from Catalog (D4), before anything is staged.
            var pet = await catalog.GetPetAsync(request.PetId, cancellationToken)
                ?? throw new EntityNotFoundException("Pet", request.PetId);

            var appointment = new Appointment
            {
                UserId = userId,
                PetId = pet.Id,
                ShelterId = pet.ShelterId,
                AppointmentDate = request.AppointmentDate?.UtcDateTime
                    ?? throw new DomainValidationException("A visit date and time are required."),
            };

            AppointmentRules.EnsureCanSchedule(appointment, timeProvider.GetUtcNow().UtcDateTime);
            AppointmentRules.EnsureSlotIsAvailable(await appointments.IsSlotTakenAsync(pet.ShelterId, appointment.AppointmentDate, cancellationToken));

            appointments.Add(appointment);
            await notifications.CreateAsync(userId, $"Your visit for pet {request.PetId} is scheduled for {appointment.AppointmentDate:O}.", cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return appointment.ToResponse();
        }

        public async Task<bool> CancelAsync(int userId, int appointmentId, CancellationToken cancellationToken = default)
        {
            var appointment = await appointments.GetForUserAsync(userId, appointmentId, cancellationToken);
            if (appointment is null)
            {
                return false;
            }

            AppointmentRules.Cancel(appointment);
            await notifications.CreateAsync(userId, $"Your visit for pet {appointment.PetId} on {appointment.AppointmentDate:O} was cancelled.", cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
