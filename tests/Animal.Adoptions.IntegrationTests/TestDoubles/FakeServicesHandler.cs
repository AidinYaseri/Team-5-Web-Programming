using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Text;
using System.Text.Json;
using Animal.Contracts;

namespace Animal.Adoptions.IntegrationTests.TestDoubles
{
    // Stands in for the Catalog and Users services. It answers with JSON made from the real provider DTOs
    // (Animal.Contracts.PetResponse and UserResponse), serialized the way ASP.NET Core does (web defaults),
    // so the Adoptions clients are tested against what the providers actually send (D4, D12).
    public sealed class FakeServicesHandler : HttpMessageHandler
    {
        public const string CatalogHost = "catalog.test";
        public const string UsersHost = "users.test";

        private readonly object _gate = new();
        private readonly List<RecordedRequest> _requests = [];

        public Dictionary<int, PetResponse> Pets { get; } = [];

        // Keyed by the token's sub, like the Users service's ExternalId.
        public Dictionary<string, UserResponse> Users { get; } = [];

        // When set, every call to that service fails this way instead of answering.
        public Func<HttpResponseMessage>? CatalogFailure { get; set; }
        public Func<HttpResponseMessage>? UsersFailure { get; set; }

        public IReadOnlyList<RecordedRequest> Requests
        {
            get
            {
                lock (_gate)
                {
                    return _requests.ToList();
                }
            }
        }

        public void Reset()
        {
            Pets.Clear();
            Users.Clear();
            CatalogFailure = null;
            CatalogUpdateFailure = null;
            UsersFailure = null;
            lock (_gate)
            {
                _requests.Clear();
            }
        }

        // Real pets with the common defaults, so tests only state what matters to them.
        public void AddPet(int id, string name, bool isAvailable = true, int shelterId = 1) =>
            Pets[id] = new PetResponse(id, name, "Dog", "Beagle", 3, isAvailable, shelterId);

        // A profile whose ExternalId (the token's sub) is the id as text, the same convention as the Milestone 4 tests.
        public void AddUser(int id) =>
            Users[id.ToString(System.Globalization.CultureInfo.InvariantCulture)] =
                new UserResponse(id, $"Adopter {id}", $"adopter{id}@example.test", "555-0100", HasPicture: false);

        // When set, only Catalog's PUT /api/pets/{id} fails this way; reading pets still works.
        public Func<HttpResponseMessage>? CatalogUpdateFailure { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            lock (_gate)
            {
                _requests.Add(new RecordedRequest(request.RequestUri!, request.Headers.Authorization?.ToString(), request.Method, body));
            }

            return request.RequestUri!.Host switch
            {
                CatalogHost => CatalogFailure?.Invoke() ?? Catalog(request, body),
                UsersHost => UsersFailure?.Invoke() ?? UsersService(request),
                _ => new HttpResponseMessage(HttpStatusCode.BadGateway)
            };
        }

        private HttpResponseMessage Catalog(HttpRequestMessage request, string? body)
        {
            var segments = request.RequestUri!.AbsolutePath.Trim('/').Split('/');
            if (segments is not ["api", "pets", var idText] || !int.TryParse(idText, out var id))
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            if (request.Method == HttpMethod.Get)
            {
                return Pets.TryGetValue(id, out var pet) ? Json(pet) : new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            // PUT /api/pets/{id} replaces every field, like Catalog. It needs a bearer token (pets.write in the real service).
            if (request.Method == HttpMethod.Put)
            {
                if (CatalogUpdateFailure is not null)
                {
                    return CatalogUpdateFailure();
                }

                if (request.Headers.Authorization is not { Scheme: "Bearer", Parameter.Length: > 0 })
                {
                    return new HttpResponseMessage(HttpStatusCode.Unauthorized);
                }

                if (!Pets.ContainsKey(id))
                {
                    return new HttpResponseMessage(HttpStatusCode.NotFound);
                }

                var update = JsonSerializer.Deserialize<UpdatePetRequest>(body ?? "{}", JsonSerializerOptions.Web)!;
                Pets[id] = new PetResponse(id, update.Name, update.Species, update.Breed ?? string.Empty, update.Age, update.IsAvailable, update.ShelterId);
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        // GET /api/users/me: "me" is whoever the forwarded token's sub says, like the real Users service.
        private HttpResponseMessage UsersService(HttpRequestMessage request)
        {
            if (request.Method != HttpMethod.Get || request.RequestUri!.AbsolutePath != "/api/users/me")
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            var authorization = request.Headers.Authorization;
            if (authorization is not { Scheme: "Bearer", Parameter: { Length: > 0 } token })
            {
                return new HttpResponseMessage(HttpStatusCode.Unauthorized);
            }

            var subject = new JwtSecurityTokenHandler().ReadJwtToken(token).Subject;
            return subject is not null && Users.TryGetValue(subject, out var user)
                ? Json(user)
                : new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        public static HttpResponseMessage Json<T>(T body) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(body, JsonSerializerOptions.Web), Encoding.UTF8, "application/json")
        };

        public sealed record RecordedRequest(Uri Uri, string? Authorization, HttpMethod Method, string? Body);
    }
}
