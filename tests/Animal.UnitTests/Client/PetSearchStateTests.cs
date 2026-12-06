using System.Net;
using Animal.Client.Contracts;
using Animal.Client.Services;

namespace Animal.UnitTests.Client
{
    // Regression coverage for the Pets page: a failed search must show the error only, never "no matches".
    public class PetSearchStateTests
    {
        private static readonly PetResponse Biscuit = new(1, "Biscuit", "Dog", "Beagle", 3, true, 1);

        [Fact]
        public void BeforeFirstSearch_IsLoading()
        {
            var state = new PetSearchState();

            Assert.True(state.IsLoading);
            Assert.False(state.ShowNoResults);
            Assert.False(state.ShowResults);
        }

        [Fact]
        public async Task ApiError_ShowsErrorAndHidesNoResults()
        {
            var state = new PetSearchState();

            await state.RunAsync(() => throw new ApiException(HttpStatusCode.InternalServerError, ["Something broke."]));

            Assert.True(state.SearchFailed);
            Assert.Equal("Something broke.", state.SearchError);
            Assert.False(state.ShowNoResults);
            Assert.False(state.ShowResults);
            Assert.False(state.IsLoading);
        }

        [Fact]
        public async Task ApiUnreachable_ShowsErrorAndHidesNoResults()
        {
            var state = new PetSearchState();

            await state.RunAsync(() => throw new HttpRequestException("refused"));

            Assert.Equal(PetSearchState.UnreachableMessage, state.SearchError);
            Assert.False(state.ShowNoResults);
            Assert.False(state.ShowResults);
        }

        [Fact]
        public async Task SuccessfulSearchWithZeroMatches_ShowsNoResults()
        {
            var state = new PetSearchState();

            await state.RunAsync(() => Task.FromResult(new List<PetResponse>()));

            Assert.True(state.ShowNoResults);
            Assert.Null(state.SearchError);
            Assert.False(state.ShowResults);
        }

        [Fact]
        public async Task RetryAfterFailure_ClearsErrorAndShowsPets()
        {
            var state = new PetSearchState();
            await state.RunAsync(() => throw new HttpRequestException("refused"));

            await state.RunAsync(() => Task.FromResult(new List<PetResponse> { Biscuit }));

            Assert.Null(state.SearchError);
            Assert.True(state.ShowResults);
            Assert.False(state.ShowNoResults);
            Assert.Equal([Biscuit], state.Pets);
        }

        [Fact]
        public async Task FailureAfterSuccess_DropsOldResults()
        {
            var state = new PetSearchState();
            await state.RunAsync(() => Task.FromResult(new List<PetResponse> { Biscuit }));

            await state.RunAsync(() => throw new HttpRequestException("refused"));

            Assert.False(state.ShowResults);
            Assert.False(state.ShowNoResults);
        }

        [Fact]
        public async Task RemovingLastPet_ShowsNoResults()
        {
            var state = new PetSearchState();
            await state.RunAsync(() => Task.FromResult(new List<PetResponse> { Biscuit }));

            state.Remove(Biscuit.Id);

            Assert.True(state.ShowNoResults);
        }
    }
}
