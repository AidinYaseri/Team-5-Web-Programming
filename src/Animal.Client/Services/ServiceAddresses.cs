namespace Animal.Client.Services
{
    // Where each typed API client sends its requests (Milestone 5, D1 and D4). These are service discovery names,
    // never host names or ports: under `aspire run` the AppHost supplies the addresses, and started on its own the
    // client reads them from the "Services" section of its configuration (appsettings.Development.json).
    // "https+http" means: use the service's https address if it has one, otherwise http.
    public static class ServiceAddresses
    {
        // Pets and shelters.
        public static readonly Uri Catalog = new("https+http://catalog/");

        // The signed-in user's profile and picture.
        public static readonly Uri Users = new("https+http://users/");

        // Adoption applications, visits and notifications.
        public static readonly Uri Adoptions = new("https+http://adoptions/");
    }
}
