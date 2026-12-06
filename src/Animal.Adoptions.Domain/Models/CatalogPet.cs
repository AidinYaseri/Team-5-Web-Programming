namespace Animal.Adoptions.Domain.Models
{
    // What the adoption rules need to know about a pet. The pet itself belongs to the Catalog service (D1);
    // the API fills this from Catalog's GET /api/pets/{id} response.
    public sealed record CatalogPet(int Id, string Name, bool IsAvailable, int ShelterId);
}
