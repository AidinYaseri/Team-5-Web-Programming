using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace Animal.Users.Api.Filters
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RequestBodyLimitAttribute : Attribute, IAsyncResourceFilter
    {
        public RequestBodyLimitAttribute(long maxBytes)
        {
            MaxBytes = maxBytes;
        }

        public long MaxBytes { get; }

        public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
        {
            var httpContext = context.HttpContext;
            var request = httpContext.Request;

            if (request.ContentLength > MaxBytes)
            {
                context.Result = PayloadTooLarge(httpContext);
                return;
            }

            var sizeFeature = httpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (sizeFeature is { IsReadOnly: false })
            {
                sizeFeature.MaxRequestBodySize = MaxBytes;
            }

            if (request.HasFormContentType)
            {
                try
                {
                    await request.ReadFormAsync(new FormOptions { MultipartBodyLengthLimit = MaxBytes }, httpContext.RequestAborted);
                }
                catch (Exception exception) when (IsBodyTooLarge(exception))
                {
                    context.Result = PayloadTooLarge(httpContext);
                    return;
                }
            }

            await next();
        }

        private static bool IsBodyTooLarge(Exception exception)
        {
            for (var current = exception; current is not null; current = current.InnerException)
            {
                if (current is BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge })
                {
                    return true;
                }
            }

            return false;
        }

        private ObjectResult PayloadTooLarge(HttpContext httpContext)
        {
            var factory = httpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
            var problem = factory.CreateProblemDetails(
                httpContext,
                statusCode: StatusCodes.Status413PayloadTooLarge,
                title: "The request is too large.",
                detail: $"The whole request must be {MaxBytes / (1024 * 1024)} MB or smaller.");

            return new ObjectResult(problem) { StatusCode = StatusCodes.Status413PayloadTooLarge };
        }
    }
}
