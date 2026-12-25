using System.Security.Cryptography;
using System.Text;
using StockPortfolio.Api.Extensions;
using StockPortfolio.Api.Interfaces;
using StockPortfolio.Api.Models;

namespace StockPortfolio.Api.Middleware
{
    public class IdempotencyMiddleware
    {
        private const int MaxKeyLength = 100;
        private readonly RequestDelegate _next;

        public IdempotencyMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IIdempotencyService idempotencyService)
        {
            var userName = context.User.GetUsername();
            if (context.GetEndpoint()?.Metadata.GetMetadata<IdempotentAttribute>() == null
                || !context.Request.Headers.TryGetValue(IdempotentAttribute.HeaderName, out var header)
                || string.IsNullOrEmpty(userName))
            {
                await _next(context);
                return;
            }

            var key = header.ToString();
            if (header.Count != 1 || string.IsNullOrWhiteSpace(key) || key.Length > MaxKeyLength)
            {
                await WriteErrorAsync(context, StatusCodes.Status400BadRequest,
                    $"Idempotency-Key must be a single value of 1 to {MaxKeyLength} characters.");
                return;
            }

            var cancellationToken = context.RequestAborted;
            var record = new IdempotencyRecord
            {
                UserName = userName,
                Key = key,
                RequestHash = await HashRequestAsync(context.Request, cancellationToken),
                CreatedAtUtc = DateTime.UtcNow
            };

            // The key and the business data are committed together, or not at all.
            await using var transaction = await idempotencyService.BeginTransactionAsync(cancellationToken);

            if (!await idempotencyService.TryReserveAsync(record, cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);
                var saved = await idempotencyService.GetAsync(userName, key, cancellationToken);
                await ReplayAsync(context, saved, record.RequestHash);
                return;
            }

            var originalBody = context.Response.Body;
            using var buffer = new MemoryStream();
            context.Response.Body = buffer;
            try
            {
                await _next(context);
                await context.Response.BodyWriter.FlushAsync(CancellationToken.None);

                if (context.Response.StatusCode is >= 200 and < 300)
                {
                    record.StatusCode = context.Response.StatusCode;
                    record.ResponseBody = Encoding.UTF8.GetString(buffer.ToArray());
                    record.ContentType = context.Response.ContentType;
                    var location = context.Response.Headers.Location.ToString();
                    record.Location = location.Length == 0 ? null : location;

                    // Not cancelled with the request, so a retry can still get the result.
                    await idempotencyService.SaveResponseAsync(CancellationToken.None);
                    await transaction.CommitAsync(CancellationToken.None);
                }
                else
                {
                    // A failed request releases the key.
                    await transaction.RollbackAsync(CancellationToken.None);
                }

                buffer.Position = 0;
                await buffer.CopyToAsync(originalBody, cancellationToken);
            }
            finally
            {
                context.Response.Body = originalBody;
            }
        }

        private static async Task<string> HashRequestAsync(HttpRequest request, CancellationToken cancellationToken)
        {
            request.EnableBuffering();
            using var data = new MemoryStream();
            var target = $"{request.Method}\n{request.Path.Value?.ToLowerInvariant()}\n{request.QueryString}\n";
            data.Write(Encoding.UTF8.GetBytes(target));
            await request.Body.CopyToAsync(data, cancellationToken);
            request.Body.Position = 0;
            return Convert.ToHexString(SHA256.HashData(data.ToArray()));
        }

        private static async Task ReplayAsync(HttpContext context, IdempotencyRecord? saved, string requestHash)
        {
            if (saved == null)
            {
                await WriteErrorAsync(context, StatusCodes.Status409Conflict, "The request could not be completed. Please retry.");
                return;
            }
            if (saved.RequestHash != requestHash)
            {
                await WriteErrorAsync(context, StatusCodes.Status422UnprocessableEntity,
                    "This Idempotency-Key was already used for a different request.");
                return;
            }

            context.Response.StatusCode = saved.StatusCode;
            context.Response.ContentType = saved.ContentType;
            if (saved.Location != null)
            {
                context.Response.Headers.Location = saved.Location;
            }
            await context.Response.WriteAsync(saved.ResponseBody ?? string.Empty, context.RequestAborted);
        }

        private static Task WriteErrorAsync(HttpContext context, int statusCode, string message)
        {
            context.Response.StatusCode = statusCode;
            return context.Response.WriteAsJsonAsync(new { message }, context.RequestAborted);
        }
    }
}
