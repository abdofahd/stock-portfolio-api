# stock-portfolio-api

ASP.NET Core Web API for managing stocks, comments and user portfolios, with Identity and JWT authentication.

## Features

- Register and log in with JWT tokens
- Create, read, update and delete stocks
- Filter, sort and page the stock list
- Comments on stocks
- A personal stock portfolio for each user

## Tech stack

- .NET 10 / ASP.NET Core Web API
- Entity Framework Core 10 with SQL Server
- ASP.NET Core Identity and JWT Bearer
- Swagger UI (Development only)

## Getting started

You need the .NET 10 SDK, SQL Server (for example SQL Server Express) and the EF Core tool:

```bash
dotnet tool install --global dotnet-ef
```

1. Clone the repository:

   ```bash
   git clone https://github.com/abdofahd/stock-portfolio-api.git
   cd stock-portfolio-api
   ```

2. Set your connection string and a JWT signing key (at least 64 characters) with User Secrets:

   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=StockPortfolioDb;Integrated Security=True;TrustServerCertificate=True" --project StockPortfolio.Api.csproj
   dotnet user-secrets set "JWT:SigningKey" "<your-long-random-key>" --project StockPortfolio.Api.csproj
   ```

3. Create the database:

   ```bash
   dotnet ef database update --project StockPortfolio.Api.csproj
   ```

4. Run the API:

   ```bash
   dotnet run --project StockPortfolio.Api.csproj --launch-profile https
   ```

5. Open Swagger at `https://localhost:7263/swagger`.

## Endpoints

All endpoints except register and login need a JWT token.

| Route | Methods |
|---|---|
| `api/account/register`, `api/account/login` | POST |
| `api/stock` | GET, POST |
| `api/stock/{id}` | GET, PUT, PATCH, DELETE |
| `api/comment` | GET |
| `api/comment/{id}` | GET, PUT, DELETE |
| `api/comment/{stockId}` | POST |
| `api/portfolio` | GET |
| `api/portfolio/{stockId}` | POST, DELETE |

`POST api/stock` and `POST api/comment/{stockId}` accept an optional `Idempotency-Key` header (1 to 100 characters). Send a new GUID for each operation and reuse it on retries: the first successful response is returned again, and nothing is created twice. Reusing a key for a different request returns `422`. Keys last 24 hours.

A stock that has comments cannot be deleted (`400`). Delete its comments first.

`GET api/stock` accepts `Symbol`, `CompanyName`, `SortBy=Symbol`, `isDescending`, `PageNumber` and `PageSize` (1 to 100).
