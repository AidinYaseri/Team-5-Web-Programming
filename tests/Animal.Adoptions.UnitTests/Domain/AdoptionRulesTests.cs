using Animal.Adoptions.Domain.Entities;
using Animal.Adoptions.Domain.Enums;
using Animal.Adoptions.Domain.Exceptions;
using Animal.Adoptions.Domain.Models;
using Animal.Adoptions.Domain.Services;

namespace Animal.Adoptions.UnitTests.Domain
{
    // Moved from Animal.UnitTests with the service (D12). The pet is now Catalog's view of it, and "already adopted"
    // comes from this service's own approved applications instead of the pet's IsAvailable flag.
    public class AdoptionRulesTests
    {
        private static CatalogPet AvailablePet(int id = 1) => new(id, "Biscuit", IsAvailable: true, ShelterId: 1);

        private static AdoptionApplication PendingApplication() =>
            new() { Id = 10, UserId = 5, PetId = 1, PetName = "Biscuit", Status = AdoptionStatus.Pending };

        [Fact]
        public void NewApplication_StartsAsPending()
        {
            Assert.Equal(AdoptionStatus.Pending, new AdoptionApplication().Status);
        }

        [Fact]
        public void EnsureCanApply_AvailablePet_DoesNotThrow()
        {
            AdoptionRules.EnsureCanApply(AvailablePet(), alreadyAdopted: false);
        }

        [Fact]
        public void EnsureCanApply_PetCatalogListsAsUnavailable_Throws()
        {
            var pet = AvailablePet() with { IsAvailable = false };

            Assert.Throws<EntityConflictException>(() => AdoptionRules.EnsureCanApply(pet, alreadyAdopted: false));
        }

        [Fact]
        public void EnsureCanApply_PetWithApprovedApplicationHere_Throws()
        {
            Assert.Throws<EntityConflictException>(() => AdoptionRules.EnsureCanApply(AvailablePet(), alreadyAdopted: true));
        }

        [Fact]
        public void Approve_PendingApplication_Approves()
        {
            var application = PendingApplication();

            AdoptionRules.Approve(application, AvailablePet(), alreadyAdopted: false);

            Assert.Equal(AdoptionStatus.Approved, application.Status);
        }

        [Theory]
        [InlineData(AdoptionStatus.Approved)]
        [InlineData(AdoptionStatus.Rejected)]
        public void Approve_ApplicationThatIsNotPending_Throws(AdoptionStatus status)
        {
            var application = PendingApplication();
            application.Status = status;

            Assert.Throws<InvalidStatusTransitionException>(() => AdoptionRules.Approve(application, AvailablePet(), alreadyAdopted: false));
        }

        // Someone else's application for the same pet was already approved.
        [Fact]
        public void Approve_PetAlreadyAdopted_ThrowsAndLeavesApplicationPending()
        {
            var application = PendingApplication();

            Assert.Throws<EntityConflictException>(() => AdoptionRules.Approve(application, AvailablePet(), alreadyAdopted: true));
            Assert.Equal(AdoptionStatus.Pending, application.Status);
        }

        // Catalog already shows the pet as unavailable because an earlier approval updated Catalog but failed to save
        // here. Approving again must work (decision D4), so Catalog's flag alone doesn't block an approval.
        [Fact]
        public void Approve_PetCatalogAlreadyListsAsUnavailable_StillApproves()
        {
            var application = PendingApplication();
            var pet = AvailablePet() with { IsAvailable = false };

            AdoptionRules.Approve(application, pet, alreadyAdopted: false);

            Assert.Equal(AdoptionStatus.Approved, application.Status);
        }

        [Fact]
        public void Approve_WrongPet_Throws()
        {
            Assert.Throws<ArgumentException>(() => AdoptionRules.Approve(PendingApplication(), AvailablePet(id: 2), alreadyAdopted: false));
        }

        [Fact]
        public void EnsureNotAlreadyApplied_NoPendingApplication_DoesNotThrow()
        {
            AdoptionRules.EnsureNotAlreadyApplied(false);
        }

        [Fact]
        public void EnsureNotAlreadyApplied_PendingApplication_ThrowsConflict()
        {
            var ex = Assert.Throws<EntityConflictException>(() => AdoptionRules.EnsureNotAlreadyApplied(true));

            Assert.Contains("already have a pending application", ex.Message);
        }

        [Fact]
        public void Reject_PendingApplication_Rejects()
        {
            var application = PendingApplication();

            AdoptionRules.Reject(application);

            Assert.Equal(AdoptionStatus.Rejected, application.Status);
        }

        [Fact]
        public void Reject_ApprovedApplication_Throws()
        {
            var application = PendingApplication();
            application.Status = AdoptionStatus.Approved;

            Assert.Throws<InvalidStatusTransitionException>(() => AdoptionRules.Reject(application));
        }
    }
}
