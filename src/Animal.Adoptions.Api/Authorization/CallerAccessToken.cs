using Microsoft.Net.Http.Headers;

namespace Animal.Adoptions.Api.Authorization
{
    // The access token the current request was authenticated with, so it can be forwarded unchanged to Users (who is
    // "me") and to Catalog (marking an adopted pet unavailable) (D4). JWT bearer only accepts it from the Authorization
    // header, so that is the only place it is read from.
    public interface ICallerAccessToken
    {
        // Null when the request has no bearer token.
        string? Value { get; }
    }

    public sealed class CallerAccessToken(IHttpContextAccessor httpContextAccessor) : ICallerAccessToken
    {
        private const string BearerPrefix = "Bearer ";

        public string? Value
        {
            get
            {
                var header = httpContextAccessor.HttpContext?.Request.Headers[HeaderNames.Authorization].ToString();
                if (string.IsNullOrEmpty(header) || !header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    return null;
                }

                var token = header[BearerPrefix.Length..].Trim();
                return token.Length == 0 ? null : token;
            }
        }
    }
}
