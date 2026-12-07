using Animal.Adoptions.Domain.Enums;

namespace Animal.Adoptions.Domain.Entities
{
    public class Appointment
    {
        public int Id { get; set; }
        // Plain ids from Users (UserId) and Catalog (PetId, ShelterId), with no foreign keys across services (D3).
        public int UserId { get; set; }
        public int PetId { get; set; }
        public int ShelterId { get; set; }
        public DateTime AppointmentDate { get; set; }
        public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;
    }
}
