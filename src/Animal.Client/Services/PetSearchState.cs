using Animal.Client.Contracts;

namespace Animal.Client.Services
{
    // What the Pets page shows after a search. A failed search is not the same as a search with no matches:
    // when the API errors or can't be reached, the page shows the error only and never "No pets match those filters."
    public sealed class PetSearchState
    {
        public const string UnreachableMessage = "Can't reach the service right now. Try again in a moment.";

        public List<PetResponse>? Pets { get; private set; }
        public string? SearchError { get; private set; }

        public bool IsLoading => Pets is null && SearchError is null;
        public bool SearchFailed => SearchError is not null;
        public bool ShowNoResults => !SearchFailed && Pets is { Count: 0 };
        public bool ShowResults => !SearchFailed && Pets is { Count: > 0 };

        public async Task RunAsync(Func<Task<List<PetResponse>>> search)
        {
            SearchError = null;
            try
            {
                Pets = await search();
            }
            catch (ApiException ex)
            {
                SearchError = ex.Message;
                Pets = null;
            }
            catch (HttpRequestException)
            {
                SearchError = UnreachableMessage;
                Pets = null;
            }
        }

        public void Remove(int petId) => Pets?.RemoveAll(pet => pet.Id == petId);
    }
}
