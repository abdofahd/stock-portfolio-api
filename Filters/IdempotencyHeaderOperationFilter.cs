using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using StockPortfolio.Api.Middleware;

namespace StockPortfolio.Api.Filters
{
    // Shows the Idempotency-Key header in Swagger.
    public class IdempotencyHeaderOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            if (!context.MethodInfo.IsDefined(typeof(IdempotentAttribute), false))
            {
                return;
            }

            operation.Parameters ??= new List<IOpenApiParameter>();
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = IdempotentAttribute.HeaderName,
                In = ParameterLocation.Header,
                Required = false,
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            });
        }
    }
}
