using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Animal.Adoptions.Domain.Entities;
using Animal.Adoptions.IntegrationTests.TestDoubles;

namespace Animal.Adoptions.IntegrationTests.Api
{
    // Moved from the Milestone 4 API tests (D12). The pet's shelter now comes from Catalog: pets 1 and 2 are both
    // at shelter 1, so they share appointment slots.
    public sealed class AppointmentsEndpointTests : IClassFixture<AdoptionsApiFactory>
    {
        private static readonly DateTime FutureSlot = new(2099, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        private readonly AdoptionsApiFactory _factory;
        private readonly HttpClient _client;

        public AppointmentsEndpointTests(AdoptionsApiFactory factory)
        {
            _factory = factory;
            Reset();
            _client = factory.CreateClient();
        }

        private void Reset(IEnumerable<Appointment>? appointments = null)
        {
            _factory.Reset(appointments: appointments);
            _factory.OtherServices.AddUser(41);
            _factory.OtherServices.AddUser(42);
            _factory.OtherServices.AddPet(1, "Biscuit", shelterId: 1);
            _factory.OtherServices.AddPet(2, "Mochi", shelterId: 1);
        }

        [Fact]
        public async Task GetMine_WithoutToken_ReturnsUnauthorized()
        {
            var response = await _client.GetAsync("/api/appointments");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetMine_WithoutReadScope_ReturnsForbidden()
        {
            UseTestToken(41, "notifications.read");

            var response = await _client.GetAsync("/api/appointments");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task GetMine_ReturnsOnlyCurrentUsersAppointments()
        {
            Reset(
            [
                new Appointment { Id = 201, UserId = 41, PetId = 1, ShelterId = 1, AppointmentDate = FutureSlot },
                new Appointment { Id = 202, UserId = 42, PetId = 2, ShelterId = 1, AppointmentDate = FutureSlot.AddDays(1) }
            ]);
            UseTestToken(41, "appointments.read");

            var result = await _client.GetFromJsonAsync<List<AppointmentResponse>>("/api/appointments");

            Assert.NotNull(result);
            Assert.Equal([201], result.Select(appointment => appointment.Id));
        }

        [Fact]
        public async Task Create_PastDate_ReturnsConflict()
        {
            UseTestToken(41, "appointments.write");

            var response = await _client.PostAsJsonAsync("/api/appointments", new
            {
                petId = 1,
                appointmentDate = new DateTime(2000, 1, 1, 10, 0, 0, DateTimeKind.Utc)
            });

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        [Fact]
        public async Task Create_PetCatalogDoesNotHave_ReturnsNotFoundAndSavesNothing()
        {
            UseTestToken(41, "appointments.write");

            var response = await BookAsync(999);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal(0, _factory.Query(db => db.Appointments.Count()));
        }

        [Fact]
        public async Task Create_TakenShelterSlot_ReturnsConflict()
        {
            UseTestToken(41, "appointments.write");
            var first = await BookAsync(1);
            UseTestToken(42, "appointments.write");

            var second = await BookAsync(2);

            Assert.Equal(HttpStatusCode.Created, first.StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        }

        [Fact]
        public async Task Create_ReturnsStringStatusAndShelterFromCatalog_AndOwnerCanCancelOnlyOnce()
        {
            UseTestToken(41, "appointments.write");
            var create = await BookAsync(1);
            var appointment = await create.Content.ReadFromJsonAsync<AppointmentResponse>();
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            Assert.NotNull(appointment);
            Assert.Equal("Scheduled", appointment.Status);
            Assert.Equal(1, appointment.ShelterId);

            UseTestToken(42, "appointments.write");
            var hiddenFromOtherOwner = await _client.PostAsync($"/api/appointments/{appointment.Id}/cancel", content: null);
            Assert.Equal(HttpStatusCode.NotFound, hiddenFromOtherOwner.StatusCode);

            UseTestToken(41, "appointments.write");
            var cancel = await _client.PostAsync($"/api/appointments/{appointment.Id}/cancel", content: null);
            var cancelAgain = await _client.PostAsync($"/api/appointments/{appointment.Id}/cancel", content: null);
            Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, cancelAgain.StatusCode);

            // One notification for booking, one for cancelling.
            Assert.Equal(2, _factory.Query(db => db.Notifications.Count(notification => notification.UserId == 41)));
        }

        private Task<HttpResponseMessage> BookAsync(int petId) => _client.PostAsJsonAsync("/api/appointments", new
        {
            petId,
            appointmentDate = FutureSlot
        });

        // A real signed access token whose sub is the user's id. users.read lets Users answer /me for it.
        private void UseTestToken(int userId, string scope) =>
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                _factory.CreateToken(userId.ToString(System.Globalization.CultureInfo.InvariantCulture), [scope, "users.read"]));

        private sealed record AppointmentResponse(int Id, int PetId, int ShelterId, DateTime AppointmentDate, string Status);
    }
}
