using Polly.Timeout;

namespace Animal.Adoptions.Api.Clients
{
    // Calls to Catalog and Users fail the same way the Milestone 4 API did (D4): a timeout becomes a TimeoutException,
    // which UnhandledExceptionHandler turns into 503. Any other failure stays an HttpRequestException, so it becomes 500.
    internal static class DependencyFailures
    {
        public static async Task<T> CallAsync<T>(string service, Func<Task<T>> call, CancellationToken cancellationToken)
        {
            try
            {
                return await call();
            }
            // The resilience handler's per-attempt or total timeout (AddServiceDefaults).
            catch (TimeoutRejectedException ex)
            {
                throw new TimeoutException($"The {service} service did not respond in time.", ex);
            }
            // HttpClient's own timeout. A cancelled request (the caller went away) is passed on unchanged.
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"The {service} service did not respond in time.", ex);
            }
        }
    }
}
