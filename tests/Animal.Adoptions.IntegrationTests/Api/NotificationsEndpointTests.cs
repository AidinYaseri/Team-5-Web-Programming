using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Animal.Adoptions.Domain.Entities;
using Animal.Adoptions.IntegrationTests.TestDoubles;

namespace Animal.Adoptions.IntegrationTests.Api
{
    // Moved from the Milestone 4 API tests (D12). The local user id now comes from the Users service.
    public sealed class NotificationsEndpointTests : IClassFixture<AdoptionsApiFactory>
    {
        private readonly AdoptionsApiFactory _factory;
        private readonly HttpClient _client;

        public NotificationsEndpointTests(AdoptionsApiFactory factory)
        {
            _factory = factory;
            factory.Reset(
            [
                new Notification { Id = 101, UserId = 41, Message = "Your visit is booked.", Date = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc) },
                new Notification { Id = 102, UserId = 41, Message = "Your application changed.", Date = new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc), IsRead = true },
                new Notification { Id = 103, UserId = 42, Message = "A private message.", Date = new DateTime(2026, 1, 4, 0, 0, 0, DateTimeKind.Utc) }
            ]);
            factory.OtherServices.AddUser(41);
            factory.OtherServices.AddUser(42);
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Get_WithoutToken_ReturnsUnauthorized()
        {
            var response = await _client.GetAsync("/api/notifications");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Get_WithoutReadScope_ReturnsForbidden()
        {
            UseTestToken("41", "appointments.read");

            var response = await _client.GetAsync("/api/notifications");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task Get_ReturnsOnlyCurrentUsersNotificationsNewestFirst()
        {
            UseTestToken("41", "notifications.read");

            var result = await _client.GetFromJsonAsync<List<NotificationResponse>>("/api/notifications");

            Assert.NotNull(result);
            Assert.Equal([102, 101], result.Select(notification => notification.Id));
            Assert.Equal("Your application changed.", result[0].Message);
        }

        [Fact]
        public async Task Get_UnreadOnly_ReturnsOnlyUnreadNotifications()
        {
            UseTestToken("41", "notifications.read");

            var result = await _client.GetFromJsonAsync<List<NotificationResponse>>("/api/notifications?unreadOnly=true");

            Assert.NotNull(result);
            Assert.Equal([101], result.Select(notification => notification.Id));
        }

        [Fact]
        public async Task MarkAsRead_CanBeCalledTwiceAndOtherUsersRowIsHidden()
        {
            UseTestToken("41", "notifications.read");

            var first = await _client.PostAsync("/api/notifications/101/read", content: null);
            var second = await _client.PostAsync("/api/notifications/101/read", content: null);
            var otherUser = await _client.PostAsync("/api/notifications/103/read", content: null);

            Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, otherUser.StatusCode);
        }

        // Signed in with the right scope, but Users has no profile for the sub: the policy needs a mapped user, so 403 (not 500).
        [Fact]
        public async Task Get_SignedInWithoutProfile_ReturnsForbidden()
        {
            UseTestToken("no-profile-yet", "notifications.read");

            var response = await _client.GetAsync("/api/notifications");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        // A token that brings its own local_user_id must not be trusted: the claims transformation strips it
        // and maps only through Users. Here Users has no profile for the sub, so the forged claim for user 41 gets nothing.
        [Fact]
        public async Task Get_WithForgedLocalUserIdClaim_IsIgnored()
        {
            UseTestToken("attacker-without-profile", "notifications.read", forgedLocalUserId: "41");

            var response = await _client.GetAsync("/api/notifications");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        // Even when the attacker has a profile (user 42), a forged local_user_id for user 41 is replaced by their own id.
        [Fact]
        public async Task Get_WithForgedLocalUserIdClaim_ReturnsOnlyOwnNotifications()
        {
            UseTestToken("42", "notifications.read", forgedLocalUserId: "41");

            var result = await _client.GetFromJsonAsync<List<NotificationResponse>>("/api/notifications");

            Assert.NotNull(result);
            Assert.Equal([103], result.Select(notification => notification.Id));
        }

        private void UseTestToken(string subject, string scope, string? forgedLocalUserId = null) =>
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                _factory.CreateToken(
                    subject,
                    [scope, "users.read"],
                    extraClaims: forgedLocalUserId is null ? null : [new System.Security.Claims.Claim("local_user_id", forgedLocalUserId)]));

        private sealed record NotificationResponse(int Id, string Message, DateTime Date, bool IsRead);
    }
}
