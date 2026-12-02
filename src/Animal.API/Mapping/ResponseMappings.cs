using Animal.Contracts;
using Animal.Domain.Entities;

namespace Animal.API.Mapping
{
    // Domain entity -> response DTO. Kept in the service, not in Animal.Contracts, so the shared contracts
    // never depend on a service's Domain project (Milestone 5, D2).
    public static class ResponseMappings
    {
        public static PetResponse ToResponse(this Pet pet) =>
            new(pet.Id, pet.Name, pet.Species, pet.Breed, pet.Age, pet.IsAvailable, pet.ShelterId);

        public static ShelterResponse ToResponse(this Shelter shelter) =>
            new(shelter.Id, shelter.Name, shelter.Address, shelter.PhoneNumber, shelter.Email);

        public static UserResponse ToResponse(this User user, bool hasPicture) =>
            new(user.Id, user.Name, user.Email, user.PhoneNumber, hasPicture);

        // Status is sent as text ("Pending", "Approved", "Rejected"), like appointments.
        public static AdoptionResponse ToResponse(this AdoptionApplication application, string petName) =>
            new(application.Id, application.PetId, petName, application.UserId, application.Status.ToString(), application.ApplicationDate);

        public static AppointmentResponse ToResponse(this Appointment appointment) =>
            new(appointment.Id, appointment.PetId, appointment.ShelterId, appointment.AppointmentDate, appointment.Status.ToString());

        public static NotificationResponse ToResponse(this Notification notification) =>
            new(notification.Id, notification.Message, notification.Date, notification.IsRead);
    }
}
