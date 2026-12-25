# CLAUDE.md

Instructions for Claude when working on **stock-portfolio-api**.

## 1. Read first

- Always read `PROJECT.md` before working on the code. It holds the endpoint list and the open items.
- If `PROJECT.md` conflicts with the code, trust the code and correct `PROJECT.md`.
- Reply in English, using brief and simple language.

## 2. Workflow and approval

1. **Analyze:** read `PROJECT.md` and the related source files. Check if the feature already exists. Check `git status` and keep uncommitted work.
2. **Plan:** explain the solution, list every file to create, change or delete, and name risks, breaking changes, database changes and needed packages.
3. **Wait:** do not modify code, configuration or migrations until I explicitly approve the plan.
4. **Implement:** only what was approved. Report unrelated problems, but do not fix them.
5. **Verify:** see section 13.
6. **Document and report:** see sections 15 and 16.

Ask when a requirement is unclear. Updating `PROJECT.md` does not need approval.

## 3. Project context

ASP.NET Core Web API for stocks, comments and user portfolios.

- .NET 10, nullable reference types and implicit usings enabled
- Project and root namespace: `StockPortfolio.Api`
- EF Core 10 with SQL Server (Windows authentication, database `StockPortfolioDb`)
- ASP.NET Core Identity with JWT Bearer
- Newtonsoft.Json (reference loops ignored), Swagger UI in Development only

| Folder | Content |
|---|---|
| `Controllers/` | Account, Stock, Comment, Portfolio |
| `Interfaces/` | Repository and service interfaces |
| `Repository/` | EF Core data access |
| `Services/` | `TokenService` (JWT creation) |
| `Data/` | `AppDBContext` |
| `Models/` | `Stock`, `Comment`, `AppUser`, `Portfolio` |
| `DTOs/` | `Account/`, `Comment/`, `Stock/` |
| `Mappers/` | Mapping extension methods |
| `Helpers/` | `QueryObject` (filter, sort, paging) |
| `Extensions/` | `ClaimsExtensions` |
| `Migrations/` | EF Core migrations |

The only custom middleware is `Middleware/IdempotencyMiddleware`, active only on `[Idempotent]` actions. There is no test project.

`dab-config.json` configures Data API builder: MCP only (REST and GraphQL off), read-only access to `Stocks` and `Comments`, anonymous role, development mode. It is separate from the Web API.

## 4. Architecture and design

The flow is **Controller -> Repository (interface) -> DbContext**.

- There is no business service layer. Do not add one, or change the architecture, without approval.
- Follow SOLID: one responsibility per class, depend on interfaces, inject through constructors.
- Keep changes consistent with the existing code. Avoid extra abstractions.

### Responsibilities

- **Controllers:** routing, authorization, model binding, simple request checks (for example "does the stock exist"), mapping to DTOs, status codes. No EF queries in controllers.
- **Repositories:** all EF Core queries and `SaveChangesAsync`. They return entities (or `null` when not found) to controllers.
- **Services:** technical work that is not data access. Today only `TokenService`.

Known exceptions, do not copy them:
- `AccountController` uses `UserManager` and `SignInManager` directly (normal for Identity). `PortfolioController` also uses `UserManager`.
- `IdempotencyService` uses `AppDBContext` directly (approved structure).
- `CommentController` injects `AppDBContext` but does not use it, and inherits `Controller` instead of `ControllerBase`.

## 5. C# naming and code style

- PascalCase for types, methods and public properties. camelCase for locals and parameters. `_camelCase` for private fields.
- Suffixes: `...Controller`, `...Repository`, `I...` for interfaces, `...Dto`, `...RequestDto`.
- End new async method names with `Async`.
- Write code, names and comments in English. Comment only what is not obvious.
- Existing code has some camelCase method names (Comment and Portfolio actions), `isDescending`, and `StockExists`. Use the standard style in new code. Do not rename existing members without approval, because it can break callers or the API.

## 6. DTOs and mapping

- Never expose EF Core entities through API responses. Also do not accept entities as request bodies.
- Use separate Create, Update, Patch and response DTOs.
- Map with static extension methods in `Mappers/` (`ToStockDto`, `ToStockFromCreateDTO`, `ToCommentDto`). No mapping library.
- `ToStockDto` reads `Comments`, so queries that return stocks must load them, or the list will be empty.
- In a PATCH DTO, `null` means "do not change".
- Never return password hashes, security stamps or other internal fields.

## 7. Entity Framework Core and database

- `AppDBContext` extends `IdentityDbContext<AppUser>`. It has `Stocks`, `Comments`, `Portfolios` and seeds the roles `Admin` and `User`.
- `Portfolio` is the many-to-many join between `AppUser` and `Stock`, with key (`AppUserId`, `StockId`).
- Money columns are `decimal(18,2)`. Set this on new money properties.
- Use async EF methods. Use `Include` or `Select` to avoid N+1 queries.
- Use `AsNoTracking()` in new read-only queries.
- Use a transaction when several saves must succeed or fail together.
- Change the schema only through EF migrations. Creating or editing a migration needs approval.
- Never run `dotnet ef database update` or `database drop`, or change data, without explicit approval.

## 8. Async and CancellationToken

- Use `async`/`await` for I/O. Never use `.Result`, `.Wait()` or `async void`.
- The current code does **not** pass `CancellationToken`. In new endpoints, accept it in the action and pass it through the repository to EF Core. Do not retrofit existing methods without approval.

## 9. REST API design

- Routes are `api/{resource}`, with `{id:int}` or `{stockId:int}` constraints.
- Use `GET` to read, `POST` to create, `PUT` to replace, `PATCH` for partial updates, `DELETE` to remove.
- `200` success, `201` created (use `CreatedAtAction` when there is a get-by-id route), `204` deleted, `400` bad request, `401` not authenticated, `403` not allowed, `404` not found.
- Existing endpoints are not fully uniform (for example, some deletes return `200`). Do not change status codes, routes or response shapes without approval.
- Collection endpoints that can grow should support paging, like `GET api/stock` with `QueryObject`.

## 10. Validation and error handling

- Validate request DTOs with Data Annotations. `[ApiController]` returns `400` automatically for invalid models.
- Validate new PATCH fields and paging values (limits and minimums).
- Handle expected cases explicitly (not found, duplicate).
- Never return exceptions or stack traces to clients. `AccountController.Register` does this today; do not copy it.
- There is no central exception handling or Problem Details setup. Propose it before adding it.
- No empty `catch` blocks. Log unexpected errors with `ILogger`, without sensitive data.

## 11. Authentication and authorization

- JWT Bearer is the default scheme. Issuer, audience, lifetime and signing key are validated.
- `TokenService` creates tokens with `unique_name` and `email` claims, signed with HMAC SHA-512, valid for 7 days.
- Stock, Comment and Portfolio controllers use `[Authorize]`. Account endpoints are anonymous.
- Get the current user with `User.GetUsername()`, then `UserManager.FindByNameAsync`. Never trust a user id sent by the client.
- The token has no user id and no role claims, so `[Authorize(Roles = ...)]` will not work yet.
- There are no ownership checks: any signed-in user can change stocks and comments. Comments have no owner.
- Password rules: at least 6 characters and a digit, plus the other Identity defaults.

## 12. Dependency injection, configuration and security

- Register new repositories and services in `Program.cs`. Existing ones are `Scoped`.
- Use constructor injection. Do not create dependencies with `new`.
- Settings used: `ConnectionStrings:DefaultConnection` and `JWT:Issuer`, `JWT:Audience`, `JWT:SigningKey`.
- Keep secrets in User Secrets or environment variables. `JWT:SigningKey` stays empty in `appsettings.json`.
- Never write or display passwords, API keys, tokens or sensitive connection strings, in code, docs, logs, terminal output or replies.
- Do not add, remove or update NuGet packages without my permission.

## 13. Testing and verification

- After every approved code change, run `dotnet build StockPortfolio.Api.csproj` and report the exact result (errors and warnings).
- Fix errors that your change introduced.
- There are no automated tests. Do not add a test project or testing packages without approval.
- A successful build does not prove behavior. State clearly what was not tested.
- If an endpoint is tested by hand (Swagger at `/swagger` in Development), say what was tried. Ask first if the test writes to the database.

## 14. Git and destructive operations

- Never run `git commit`, `git push` or `git reset` without my permission.
- Never discard or overwrite my uncommitted changes (including through `checkout` or `restore`).
- Never delete files, drop a database or run a database update without my explicit approval.

## 15. Documentation

- Update `PROJECT.md` in the same task after changes to endpoints, models, project structure, architecture or coding patterns. Tell me what changed.
- Keep it short, match the code, and keep its current language (Arabic).
- Update this file when a rule or convention changes.
- Never put secrets in either file.

## 16. Final report

End every implementation report with:

1. What was done and any important decision.
2. The `dotnet build` result and tests run.
3. What was not tested, and remaining issues.
4. Updates to `PROJECT.md`.
5. A summary of changed files.
