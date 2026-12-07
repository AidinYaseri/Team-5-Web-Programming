using Animal.Adoptions.Domain.Entities;
using Animal.Adoptions.Domain.Models;
using Animal.Contracts;

namespace Animal.Adoptions.Api.Mapping
{
    // Domain entity <-> shared DTO. Kept in the service, not in Animal.Contracts, so the shared contracts
    // never depend on a service's Domain project (D2).
    public static class ResponseMappings
    {
        // Status is sent as text ("Pending", "Approved", "Rejected"), like appointments.
        public static AdoptionResponse ToResponse(this AdoptionApplication application) =>
            new(application.Id, application.PetId, application.PetName, application.UserId, application.Status.ToString(), application.ApplicationDate);

        public static AppointmentResponse ToResponse(this Appointment appointment) =>
            new(appointment.Id, appointment.PetId, appointment.ShelterId, appointment.AppointmentDate, appointment.Status.ToString());

        public static NotificationResponse ToResponse(this Notification notification) =>
            new(notification.Id, notification.Message, notification.Date, notification.IsRead);

        // Catalog's response, reduced to what the adoption rules need.
        public static CatalogPet ToCatalogPet(this PetResponse pet) =>
            new(pet.Id, pet.Name, pet.IsAvailable, pet.ShelterId);
    }
}
