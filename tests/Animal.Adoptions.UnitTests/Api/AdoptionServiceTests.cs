using Animal.Adoptions.Api.Clients;
using Animal.Adoptions.Api.Services;
using Animal.Adoptions.Data.Repositories;
using Animal.Adoptions.Domain.Entities;
using Animal.Adoptions.Domain.Enums;
using Animal.Adoptions.Domain.Exceptions;
using Animal.Contracts;

namespace Animal.Adoptions.UnitTests.Api
{
    // Tests the orchestration in AdoptionService with fakes: rules are applied, notifications are staged,
    // and everything is saved exactly once (or not at all when a rule or a Catalog call fails).
    public class AdoptionServiceTests
    {
        private static readonly DateTimeOffset Now = new(2026, 11, 5, 12, 0, 0, TimeSpan.Zero);

        private readonly FakeAdoptionRepository _adoptions = new();
        private readonly FakeCatalogClient _catalog = new();
        private readonly FakeNotificationService _notifications = new();
        private readonly FakeUnitOfWork _unitOfWork = new();
        private readonly AdoptionService _service;

        public AdoptionServiceTests()
        {
            _catalog.Pets.Add(new PetResponse(1, "Biscuit", "Dog", "Beagle", 3, true, 1));
            _catalog.Pets.Add(new PetResponse(3, "Rex", "Dog", "German Shepherd", 7, false, 2));
            _service = new AdoptionService(_adoptions, _catalog, _notifications, _unitOfWork, new FixedTimeProvider(Now));
        }

        [Fact]
        public async Task ApplyAsync_AvailablePet_AddsPendingWithPetNameNotifiesAndSavesOnce()
        {
            var result = await _service.ApplyAsync(51, new CreateAdoptionRequest { PetId = 1 });

            var added = Assert.Single(_adoptions.Items);
            Assert.Equal(AdoptionStatus.Pending, added.Status);
            Assert.Equal(51, added.UserId);
            Assert.Equal("Biscuit", added.PetName);
            Assert.Equal(Now.UtcDateTime, added.ApplicationDate);
            Assert.Equal("Biscuit", result.PetName);
            Assert.Equal("Pending", result.Status);
            Assert.Single(_notifications.Created, n => n.UserId == 51);
            Assert.Equal(1, _unitOfWork.SaveCount);
        }

        [Fact]
        public async Task ApplyAsync_UnavailablePet_ThrowsConflictAndSavesNothing()
        {
            await Assert.ThrowsAsync<EntityConflictException>(() => _service.ApplyAsync(51, new CreateAdoptionRequest { PetId = 3 }));

            Assert.Empty(_adoptions.Items);
            Assert.Empty(_notifications.Created);
            Assert.Equal(0, _unitOfWork.SaveCount);
        }

        // Catalog still lists the pet as available, but this service already approved someone for it.
        [Fact]
        public async Task ApplyAsync_PetAlreadyAdoptedHere_ThrowsConflictAndSavesNothing()
        {
            _adoptions.Items.Add(new AdoptionApplication { Id = 9, UserId = 52, PetId = 1, PetName = "Biscuit", Status = AdoptionStatus.Approved });

            await Assert.ThrowsAsync<EntityConflictException>(() => _service.ApplyAsync(51, new CreateAdoptionRequest { PetId = 1 }));

            Assert.Equal(0, _unitOfWork.SaveCount);
        }

        [Fact]
        public async Task ApplyAsync_AlreadyPending_ThrowsConflictAndSavesNothing()
        {
            _adoptions.Items.Add(new AdoptionApplication { Id = 9, UserId = 51, PetId = 1, Status = AdoptionStatus.Pending });

            await Assert.ThrowsAsync<EntityConflictException>(() => _service.ApplyAsync(51, new CreateAdoptionRequest { PetId = 1 }));

            Assert.Equal(0, _unitOfWork.SaveCount);
        }

        [Fact]
        public async Task ApplyAsync_UnknownPet_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.ApplyAsync(51, new CreateAdoptionRequest { PetId = 999 }));

            Assert.Equal(0, _unitOfWork.SaveCount);
        }

        [Fact]
        public async Task ApplyAsync_CatalogFails_ThrowsAndSavesNothing()
        {
            _catalog.Failure = new HttpRequestException("Catalog is down.");

            await Assert.ThrowsAsync<HttpRequestException>(() => _service.ApplyAsync(51, new CreateAdoptionRequest { PetId = 1 }));

            Assert.Empty(_adoptions.Items);
            Assert.Empty(_notifications.Created);
            Assert.Equal(0, _unitOfWork.SaveCount);
        }

        [Fact]
        public async Task ApproveAsync_ApprovesRejectsOthersNotifiesAllAndSavesOnce()
        {
            _adoptions.Items.Add(new AdoptionApplication { Id = 1, UserId = 51, PetId = 1, PetName = "Biscuit", Status = AdoptionStatus.Pending });
            _adoptions.Items.Add(new AdoptionApplication { Id = 2, UserId = 52, PetId = 1, PetName = "Biscuit", Status = AdoptionStatus.Pending });
            _adoptions.Items.Add(new AdoptionApplication { Id = 3, UserId = 53, PetId = 1, PetName = "Biscuit", Status = AdoptionStatus.Rejected });

            await _service.ApproveAsync(1);

            Assert.Equal(AdoptionStatus.Approved, _adoptions.Items[0].Status);
            Assert.Equal(AdoptionStatus.Rejected, _adoptions.Items[1].Status);
            Assert.Equal([51, 52], _notifications.Created.Select(n => n.UserId).Order());
            Assert.Equal(1, _unitOfWork.SaveCount);
        }

        [Fact]
        public async Task ApproveAsync_NotPending_ThrowsAndSavesNothing()
        {
            _adoptions.Items.Add(new AdoptionApplication { Id = 1, UserId = 51, PetId = 1, Status = AdoptionStatus.Rejected });

            await Assert.ThrowsAsync<InvalidStatusTransitionException>(() => _service.ApproveAsync(1));

            Assert.Equal(0, _unitOfWork.SaveCount);
        }

        [Fact]
        public async Task ApproveAsync_CatalogFails_ThrowsAndLeavesApplicationPending()
        {
            _adoptions.Items.Add(new AdoptionApplication { Id = 1, UserId = 51, PetId = 1, Status = AdoptionStatus.Pending });
            _catalog.Failure = new TimeoutException("Catalog is slow.");

            await Assert.ThrowsAsync<TimeoutException>(() => _service.ApproveAsync(1));

            Assert.Equal(AdoptionStatus.Pending, _adoptions.Items[0].Status);
            Assert.Empty(_notifications.Created);
            Assert.Equal(0, _unitOfWork.SaveCount);
        }

        // Rejecting needs nothing from Catalog: the pet's name was kept with the application.
        [Fact]
        public async Task RejectAsync_WorksWithoutCatalog_AndNamesThePet()
        {
            _adoptions.Items.Add(new AdoptionApplication { Id = 1, UserId = 51, PetId = 1, PetName = "Biscuit", Status = AdoptionStatus.Pending });
            _catalog.Failure = new HttpRequestException("Catalog is down.");

            await _service.RejectAsync(1);

            Assert.Equal(AdoptionStatus.Rejected, _adoptions.Items[0].Status);
            Assert.Contains(_notifications.Created, n => n.UserId == 51 && n.Message.Contains("Biscuit"));
            Assert.Equal(1, _unitOfWork.SaveCount);
        }

        [Fact]
        public async Task GetAsync_SomeoneElsesApplication_ReadsAsNotFoundUnlessReviewer()
        {
            _adoptions.Items.Add(new AdoptionApplication { Id = 1, UserId = 51, PetId = 1, Status = AdoptionStatus.Pending });

            await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.GetAsync(1, requesterUserId: 52, requesterCanReview: false));
            Assert.Equal(1, (await _service.GetAsync(1, requesterUserId: 51, requesterCanReview: false)).Id);
            Assert.Equal(1, (await _service.GetAsync(1, requesterUserId: null, requesterCanReview: true)).Id);
        }

        private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => now;
        }

        private sealed class FakeCatalogClient : ICatalogClient
        {
            public List<PetResponse> Pets { get; } = [];
            public Exception? Failure { get; set; }

            public Task<PetResponse?> GetPetAsync(int petId, CancellationToken cancellationToken = default) =>
                Failure is not null
                    ? Task.FromException<PetResponse?>(Failure)
                    : Task.FromResult(Pets.FirstOrDefault(p => p.Id == petId));
        }

        private sealed class FakeAdoptionRepository : IAdoptionRepository
        {
            public List<AdoptionApplication> Items { get; } = [];

            public Task<AdoptionApplication?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
                Task.FromResult(Items.FirstOrDefault(a => a.Id == id));

            public Task<List<AdoptionApplication>> GetForUserAsync(int userId, CancellationToken cancellationToken = default) =>
                Task.FromResult(Items.Where(a => a.UserId == userId).ToList());

            public Task<List<AdoptionApplication>> SearchAsync(AdoptionStatus? status, CancellationToken cancellationToken = default) =>
                Task.FromResult(Items.Where(a => status is null || a.Status == status).ToList());

            public Task<bool> HasPendingAsync(int userId, int petId, CancellationToken cancellationToken = default) =>
                Task.FromResult(Items.Any(a => a.UserId == userId && a.PetId == petId && a.Status == AdoptionStatus.Pending));

            public Task<bool> HasApprovedForPetAsync(int petId, CancellationToken cancellationToken = default) =>
                Task.FromResult(Items.Any(a => a.PetId == petId && a.Status == AdoptionStatus.Approved));

            public Task<List<AdoptionApplication>> GetOtherPendingForPetAsync(int petId, int exceptApplicationId, CancellationToken cancellationToken = default) =>
                Task.FromResult(Items.Where(a => a.PetId == petId && a.Id != exceptApplicationId && a.Status == AdoptionStatus.Pending).ToList());

            public void Add(AdoptionApplication application) => Items.Add(application);
        }

        private sealed class FakeNotificationService : INotificationService
        {
            public List<(int UserId, string Message)> Created { get; } = [];

            public Task CreateAsync(int userId, string message, CancellationToken cancellationToken = default)
            {
                Created.Add((userId, message));
                return Task.CompletedTask;
            }

            public Task<IReadOnlyList<NotificationResponse>> GetForUserAsync(int userId, bool unreadOnly, CancellationToken cancellationToken = default) =>
                Task.FromResult<IReadOnlyList<NotificationResponse>>([]);

            public Task<bool> MarkAsReadAsync(int userId, int notificationId, CancellationToken cancellationToken = default) =>
                Task.FromResult(false);
        }

        private sealed class FakeUnitOfWork : IUnitOfWork
        {
            public int SaveCount { get; private set; }

            public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            {
                SaveCount++;
                return Task.FromResult(1);
            }
        }
    }
}
