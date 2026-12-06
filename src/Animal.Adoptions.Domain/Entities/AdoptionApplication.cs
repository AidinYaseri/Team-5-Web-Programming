using Animal.Adoptions.Domain.Enums;

namespace Animal.Adoptions.Domain.Entities
{
    public class AdoptionApplication
    {
        public int Id { get; set; }

        // The Users service's id for the applicant. A plain id: users live in another service (D3), so no foreign key.
        public int UserId { get; set; }

        // The Catalog service's id for the pet. A plain id, checked through the Catalog API (D3, D4).
        public int PetId { get; set; }

        // The pet's name when the application was made. Pets live in Catalog now, so lists and notifications can't
        // join on a Pets table anymore; keeping the name here avoids one Catalog call per row.
        public string PetName { get; set; } = string.Empty;

        public AdoptionStatus Status { get; set; } = AdoptionStatus.Pending;
        public DateTime ApplicationDate { get; set; }
    }
}
