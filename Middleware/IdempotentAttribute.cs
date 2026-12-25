namespace StockPortfolio.Api.Middleware
{
    // Marks an action that accepts the optional Idempotency-Key header.
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class IdempotentAttribute : Attribute
    {
        public const string HeaderName = "Idempotency-Key";
    }
}
