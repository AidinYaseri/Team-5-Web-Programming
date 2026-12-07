using Animal.Adoptions.Domain.Entities;
using Animal.Adoptions.Domain.Enums;
using Animal.Adoptions.Domain.Exceptions;
using Animal.Adoptions.Domain.Models;

namespace Animal.Adoptions.Domain.Services
{
    // Pure business rules for adoption applications. Only Pending applications can be approved or rejected.
    //
    // Before the split, approving also set the pet's IsAvailable to false in the same database. Pets now belong to
    // Catalog (D1, D3): the service asks Catalog to mark the pet unavailable (D4), and an approved application here
    // is what marks the pet as adopted for this service: nobody can apply for it again, and no second application
    // can be approved.
    public static class AdoptionRules
    {
        // A pet that Catalog lists as unavailable, or that already has an approved application here,
        // conflicts with the current data, so 409 (WI-9 acceptance criteria).
        public static void EnsureCanApply(CatalogPet pet, bool alreadyAdopted)
        {
            ArgumentNullException.ThrowIfNull(pet);

            if (!pet.IsAvailable || alreadyAdopted)
            {
                throw new EntityConflictException($"Pet {pet.Id} is not available for adoption.");
            }
        }

        // One open application per adopter and pet. Other adopters can still apply for the same pet.
        public static void EnsureNotAlreadyApplied(bool hasPendingApplication)
        {
            if (hasPendingApplication)
            {
                throw new EntityConflictException("You already have a pending application for this pet.");
            }
        }

        // Only another approved application for the pet blocks this one. Catalog showing the pet as unavailable does not:
        // marking it unavailable is the first step of approving (D4), so if that worked but saving the approval didn't,
        // approving again must still succeed.
        public static void Approve(AdoptionApplication application, CatalogPet pet, bool alreadyAdopted)
        {
            ArgumentNullException.ThrowIfNull(application);
            ArgumentNullException.ThrowIfNull(pet);

            if (application.PetId != pet.Id)
            {
                throw new ArgumentException($"Application {application.Id} is for pet {application.PetId}, not pet {pet.Id}.", nameof(pet));
            }

            EnsurePending(application, "approved");

            if (alreadyAdopted)
            {
                throw new EntityConflictException($"Pet {pet.Id} has already been adopted.");
            }

            application.Status = AdoptionStatus.Approved;
        }

        public static void Reject(AdoptionApplication application)
        {
            ArgumentNullException.ThrowIfNull(application);

            EnsurePending(application, "rejected");

            application.Status = AdoptionStatus.Rejected;
        }

        private static void EnsurePending(AdoptionApplication application, string action)
        {
            if (application.Status != AdoptionStatus.Pending)
            {
                throw new InvalidStatusTransitionException(
                    $"Application {application.Id} is {application.Status} and can't be {action}.");
            }
        }
    }
}
