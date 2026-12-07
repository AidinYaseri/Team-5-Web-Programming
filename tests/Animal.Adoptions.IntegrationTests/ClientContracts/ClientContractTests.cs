extern alias ClientApp;

using Animal.Adoptions.Domain.Entities;
using Animal.Adoptions.IntegrationTests.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ClientModels = ClientApp::Animal.Client.Contracts;
using ClientServices = ClientApp::Animal.Client.Services;

namespace Animal.Adoptions.IntegrationTests.ClientContracts
{
    // WI-6: the Blazor client's adoption, appointment and notification classes now call the Adoptions service (D1), so
    // their contract tests run against it instead of the Milestone 4 API. Each request must be accepted, and every
    // response field must reach the client unchanged. Moved from Animal.IntegrationTests/ClientContracts.
    public sealed class ClientContractTests
    {
        [Fact]
        public async Task AdoptionsApiClient_ApplyIsAcceptedAndEveryResponseFieldMatches()
        {
            var now = new DateTimeOffset(2035, 2, 3, 12, 0, 0, TimeSpan.Zero);
            using var factory = new AdoptionsApiFactory(FixedClock(now));
            factory.Reset();
            factory.OtherServices.AddUser(51);
            factory.OtherServices.AddPet(1, "Biscuit");

            using var http = factory.CreateAuthenticatedClient("51", ["adoptions.read", "adoptions.write", "users.read"]);
            var adoptions = new ClientServices.AdoptionsApiClient(http);

            var created = await adoptions.ApplyAsync(1);
            Assert.True(created.Id > 0);
            Assert.Equal(1, created.PetId);
            Assert.Equal("Biscuit", created.PetName);
            Assert.Equal(51, created.UserId);
            Assert.Equal("Pending", created.Status);
            Assert.Equal(now.UtcDateTime, created.ApplicationDate);

            var mine = await adoptions.GetMineAsync();
            Assert.Equal(created, Assert.Single(mine));
        }

        [Fact]
        public async Task AppointmentsApiClient_BookingIsAcceptedAndEveryResponseFieldMatches()
        {
            var now = new DateTimeOffset(2036, 3, 4, 12, 0, 0, TimeSpan.Zero);
            using var factory = new AdoptionsApiFactory(FixedClock(now));
            factory.Reset();
            factory.OtherServices.AddUser(41);
            factory.OtherServices.AddPet(1, "Biscuit", shelterId: 3);

            using var http = factory.CreateAuthenticatedClient("41", ["appointments.read", "appointments.write", "users.read"]);
            var appointments = new ClientServices.AppointmentsApiClient(http);
            var requestedDate = now.AddDays(14).UtcDateTime;

            var created = await appointments.CreateAsync(new ClientModels.CreateAppointmentRequest
            {
                PetId = 1, AppointmentDate = requestedDate
            });
            Assert.True(created.Id > 0);
            Assert.Equal(1, created.PetId);
            // The shelter comes from Catalog's answer for the pet.
            Assert.Equal(3, created.ShelterId);
            Assert.Equal(requestedDate, created.AppointmentDate);
            Assert.Equal("Scheduled", created.Status);

            var mine = await appointments.GetMineAsync();
            Assert.Equal(created, Assert.Single(mine));
        }

        [Fact]
        public async Task NotificationsApiClient_MapsEveryFieldAndMarkReadIsAccepted()
        {
            const int userId = 61;
            const int notificationId = 601;
            var date = new DateTime(2037, 4, 5, 10, 30, 0, DateTimeKind.Utc);
            using var factory = new AdoptionsApiFactory();
            factory.Reset(
            [
                new Notification { Id = notificationId, UserId = userId, Message = "Contract test notification", Date = date, IsRead = false }
            ]);
            factory.OtherServices.AddUser(userId);

            using var http = factory.CreateAuthenticatedClient("61", ["notifications.read", "users.read"]);
            var notifications = new ClientServices.NotificationsApiClient(http);

            var notification = Assert.Single(await notifications.GetAsync(unreadOnly: true));
            Assert.Equal(notificationId, notification.Id);
            Assert.Equal("Contract test notification", notification.Message);
            Assert.Equal(date, notification.Date);
            Assert.False(notification.IsRead);

            await notifications.MarkAsReadAsync(notificationId);

            var markedRead = Assert.Single(await notifications.GetAsync(unreadOnly: false));
            Assert.Equal(notificationId, markedRead.Id);
            Assert.Equal("Contract test notification", markedRead.Message);
            Assert.Equal(date, markedRead.Date);
            Assert.True(markedRead.IsRead);
            Assert.Empty(await notifications.GetAsync(unreadOnly: true));
        }

        private static Action<IServiceCollection> FixedClock(DateTimeOffset now) => services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedTimeProvider(now));
        };

        private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => utcNow;
        }
    }
}
