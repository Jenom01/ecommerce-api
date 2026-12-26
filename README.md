# E-Commerce API
 
Ahmed Mostafa Matar · Dec 26, 2026
 
A clothing store API built with ASP.NET Core, Entity Framework Core, Redis, ASP.NET Core Identity with JWT, Stripe payments and Clean Architecture. This document explains every pattern and setting in it: what it is, what problem it solves, and where it lives.
 
## Contents
 
1. [The big picture](#1-the-big-picture)
2. [Domain layer](#2-domain-layer)
3. [Infrastructure layer](#3-infrastructure-layer)
4. [Application layer](#4-application-layer)
5. [API layer](#5-api-layer)
6. [Caching and the basket](#6-caching-and-the-basket)
7. [Identity and JWT](#7-identity-and-jwt)
8. [Orders](#8-orders)
9. [Payments and refunds](#9-payments-and-refunds)
10. [Every pattern in one table](#10-every-pattern-in-one-table)
 
## Quick start
 
Needs the .NET 11 SDK, SQL Server (Express is enough), Docker (for Redis) and, for payments, the Stripe CLI and a Stripe account in test mode.
 
```powershell
docker compose up -d redis
cd src/E_Commerce.API
dotnet user-secrets set "Jwt:Key" "<at least 32 characters>"
dotnet user-secrets set "Stripe:SecretKey" "sk_test_..."
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_..."     # printed by: stripe listen
dotnet user-secrets set "Seed:SuperAdminEmail" "admin@example.com"
dotnet user-secrets set "Seed:SuperAdminPassword" "<a strong password>"
dotnet run                                                      # Development: migrates and seeds
stripe listen --forward-to https://localhost:<port>/api/v1/payments/webhook
```
 
Each `.http` file next to `Program.cs` (`Auth`, `Baskets`, `Orders`, `Payments`, `Products`) holds one request per route, including the error cases. They read `host` and the test credentials from `http-client.env.json` (pick the `dev` environment in Visual Studio). The admin login for the refund tests goes in `http-client.env.json.user`, which Git ignores.
 
## 1. The big picture
 
My solution is four projects arranged so that code references point inward, toward the business model. Almost every choice below follows from that one rule.
 
```mermaid
flowchart LR
    API --> Application --> Domain
    API --> Infrastructure
    Infrastructure --> Domain
```
 
An arrow means "references". Everything points toward `Domain`, which references nothing. `Application` and `Infrastructure` do not reference each other: both depend only on `Domain`, and `API` wires them together.
 
A request travels like this:
 
```mermaid
flowchart LR
    C([Client]) -- "GET /api/v1/products" --> E["API<br/>ProductEndpoints"]
    E --> S["Application<br/>ProductService"]
    S -- "specification" --> R["Infrastructure<br/>GenericRepository"]
    R -- "one SELECT, DTO columns only" --> DB[(SQL Server)]
    DB --> R
    R -- "DTOs" --> S
    S -- "Result" --> E
    E -- "JSON" --> C
```
 
The service describes what it wants as a specification (filter, order, page, shape). The repository turns that into one SQL query that returns DTOs directly, and the API turns the `Result` into JSON.
 
**Why layers at all.** Without them, business rules end up mixed with SQL and HTTP code. Changing the database or web framework then means rewriting logic, and nothing can be tested without a running database. Layers keep the rules in one place that doesn't know how it is stored or delivered.
 
**The dependency rule.** Inner projects never reference outer ones. This is Clean Architecture, Onion Architecture and Hexagonal Architecture: three names for the same idea. The compiler enforces it through `ProjectReference` entries, so breaking it fails the build.
 
| Project | References | Why |
| --- | --- | --- |
| `Domain` | Nothing | The center must compile alone |
| `Application` | Domain | Use cases use entities and contracts |
| `Infrastructure` | Domain | It implements Domain's contracts, and needs nothing from Application |
| `API` | Application, Infrastructure | Infrastructure only so `Program.cs` can register implementations and run database initialization |
 
Application also uses one small package, `Microsoft.Extensions.Caching.Abstractions`, for the `HybridCache` type. It is an abstraction, like `IConfiguration`, so Application still references no implementation.
 
**Dependency inversion.** The inner layer declares an interface (`IUnitOfWork`), and the outer layer implements it (`UnitOfWork`). At runtime the call goes outward, to the database. In source code the reference goes inward. This is the "D" in SOLID, and it is what makes the rule possible.
 
**Dependency injection (DI) and the composition root.** A class asks for what it needs in its constructor (for example `ProductService(IUnitOfWork unitOfWork, PictureUrlSettings pictureUrl)`), and the DI container creates and passes those objects. No class calls `new` on its own collaborators. Each layer registers its services in one extension method (`AddApplication`, `AddInfrastructure`), and `Program.cs` is the composition root: the single place that knows every implementation.
 
| Lifetime | New instance | Used for |
| --- | --- | --- |
| Singleton | Once for the whole app | `TimeProvider`, `PictureUrlSettings`, `BasketSettings`, `IConnectionMultiplexer`, `RedisBasketRepository`, `HybridCache`, `JwtSettings`, `JwtTokenGenerator`, `PaymentSettings`, `StripeSettings`, `StripeClient` |
| Scoped | Once per HTTP request | `StoreDbContext`, `UnitOfWork`, `ProductService`, `BasketService`, `CachedProductLookup`, the interceptor, `AppIdentityDbContext`, `IdentityService`, `AuthService`, `OrderService`, `PaymentService`, `PaymentExpiryService`, `StripeGateway` (as `IPaymentGateway`) |
| Transient | Every time requested | Endpoint classes, which hold no state |
| Hosted service | Once, for the life of the app | `UnpaidOrderExpiryWorker`. It is a singleton, so it opens a new scope for each piece of work |
 
A longer-lived service must never depend on a shorter-lived one. A singleton holding a scoped `DbContext` would reuse one context across requests and break.
 
**SOLID in this project.**
 
- **Single responsibility:** one class per job (a seeder seeds, an interceptor stamps dates, a handler writes errors).
- **Open/closed:** a new endpoint or entity configuration is a new class, found automatically, with no edits to existing ones.
- **Liskov and interface segregation:** small interfaces (`IEndpoint` has one method) that any implementation can honor.
- **Dependency inversion:** described above.
 
**Project-level settings.** `net11.0` is required for C# 15 union types. `Nullable` enabled makes the compiler track possible nulls, which is why you see `= default!` ("I promise this is set before use", used for properties EF Core fills in). `ImplicitUsings` adds common `using` lines, so we never write `using System;`. The `.slnx` file is the newer, simpler solution format. Most classes are `internal`, and `sealed` where nothing inherits from them, so other projects can only reach them through interfaces.
 
Settings shared by every project live once at the solution root, and MSBuild finds them by their exact file names: `Directory.Build.props` (target framework, `Nullable`, `ImplicitUsings`), `Directory.Packages.props` (central package versions, so each `.csproj` lists packages without versions) and `.editorconfig` (file-scoped namespaces, `_camelCase` private fields).
 
**Solution layout.** The projects sit in real `src/` folders, with `tests/` beside it. Solution folders in Visual Studio are virtual, so the folders on disk have to match them on purpose.
 
```text
E_Commerce.slnx
README.md
.editorconfig
.gitattributes
.gitignore
Directory.Build.props
Directory.Packages.props
docker-compose.yml
src/
  E_Commerce.Domain/          Baskets, Common, Contracts, Entities, Identity, Orders, Payments
  E_Commerce.Application/     Common/Caching, Common/Pagination, Results, Specifications,
                              Baskets/Dtos, Identity/Dtos, Orders (Dtos, Projections, Specifications),
                              Payments (Dtos), Products/Dtos, Projections, Specifications
  E_Commerce.Infrastructure/  Caching, Data/Configurations, Interceptors, Migrations,
                              Seed, Identity (Configurations, Migrations), Payments (Stripe), Redis, Repositories
  E_Commerce.API/             Authentication, Endpoints, ExceptionHandling, Filters, Responses, Workers
tests/
```
 
## 2. Domain layer
 
The Domain holds the business model and the contracts the outside world must fulfill. It has no packages and no references, so nothing in it knows about SQL, HTTP or any framework.
 
### Base types
 
**`BaseEntity<TKey>`** is the parent of every entity. It gives each one an `Id`, `CreatedAt`, `UpdatedAt` and `IsDeleted`, so code such as the repository and the interceptor can treat all entities alike. The key type is a generic parameter, so a future entity can use `int` or `Guid`. Setters are `protected` or `private`: outside code cannot assign an ID or a date. Only the entity itself and EF Core (which sets values through reflection) can.
 
**`IAuditableEntity`** is a small interface with the same audit members. It exists because `BaseEntity<Guid>` and `BaseEntity<int>` are unrelated types to the compiler, so the interceptor could not say "all entities" with the generic class. One non-generic interface solves that, and it also separates two ideas: having an identity versus having changes tracked.
 
**`Guid` keys.** A GUID is created without asking the database, cannot be guessed (an integer ID reveals how many rows exist and invites `/products/1`, `/products/2`), and stays unique across systems. The cost is 16 bytes instead of 4. I let EF Core generate them: on SQL Server it produces sequential GUIDs, which keep the index compact, unlike random `Guid.NewGuid()` values.
 
**Soft delete.** `IsDeleted` plus `MarkAsDeleted()` mark a row as removed instead of erasing it. It keeps history, keeps foreign keys from dangling, and lets a mistaken delete be undone. `MarkAsDeleted()` returns early when already deleted, so calling it twice is harmless. The query filter (Infrastructure section) hides these rows automatically.
 
### Rich entities: `Product`, `ProductBrand`, `ProductType`
 
An **anemic** model is a class with public getters and setters, where any code can put it in an invalid state (negative price, empty name). A **rich** model protects itself:
 
- **Private setters:** values change only through methods such as `ChangePrice`, `Rename`, `UpdateDetails`.
- **Private constructors plus a `Create` factory:** the only way to build an object is through validation, so an invalid `Product` cannot exist. A second private parameterless constructor exists purely so EF Core can materialize rows.
- **Validation inside the entity:** `ArgumentException.ThrowIfNullOrWhiteSpace`, length checks and `price <= 0` checks throw exceptions. These guard against programming mistakes, since user input is validated before it reaches the entity.
- **`Trim()`** normalizes input so `" Nike "` and `"Nike"` are the same value.
- **Constants** such as `MaxNameLength` are used twice, by the validation and by the database configuration, so each limit is defined once.
- **`BrandId` plus `Brand`:** the ID is the foreign key stored in the column, and the navigation property lets code read the related object.
- **`private readonly List<Product> _products` exposed as `IReadOnlyCollection`:** callers can read a brand's products but cannot add to the list behind the entity's back. EF Core fills the private field by convention.
- **`decimal` for `Price`:** `double` cannot represent money exactly.
 
### Contracts
 
**`IGenericRepository<TEntity, TKey>`** is the **Repository pattern**: an interface that looks like an in-memory collection, so business code never writes queries.
 
| Method | Purpose |
| --- | --- |
| `GetByIdAsync` | One entity by key |
| `GetAllAsync()` | Every entity, untracked |
| `GetAsync(spec)`, `GetAllAsync(spec)` | One or many, described by a projected specification. They return DTOs |
| `GetPagedAsync(spec)` | One page plus the total count, as a `PagedResult`. Overloads for entities and for projected specifications |
| `CountAsync(spec)` | The number of rows matching the filter |
| `Add`, `Update`, `Delete` | Record intent only. Nothing reaches the database until `SaveChangesAsync` |
 
In practice every endpoint uses the projected forms, which return DTOs. The entity forms are for future write paths. The interface is generic so the operations are written once for every entity, and the constraint `where TEntity : BaseEntity<TKey>` limits it to real entities. Methods take a `CancellationToken` so the database query stops if the client disconnects, and return `Task<TEntity?>` where `?` means "may be null".
 
**`ISpecification<TEntity, TKey>`** is the **Specification pattern**: a query described as an object. It carries:
 
- `Criteria`: a list of filters, combined with AND.
- `IncludePaths`: related data to load (entity reads only).
- `OrderExpressions`: the sort keys, in order.
- `Skip` and `Take`: the page window.
 
**`ISpecification<TEntity, TKey, TResult>`** adds a `Selector`: the shape of the result, so the query can return DTOs.
 
It solves two problems. A generic repository cannot know which filter, related data, order or page each query needs. And exposing EF Core's `Include` or `Where` types would drag EF into the Domain. Filters and selectors are `Expression<Func<...>>`, not `Func<...>`: an expression is data that EF can translate to SQL, while a plain function would force loading every row and filtering in memory.
 
**`IUnitOfWork`** is the **Unit of Work pattern**: one object that hands out repositories and commits all their changes together with `SaveChangesAsync`. Changes made through several repositories are saved in a single transaction, so either everything is written or nothing is.
 
In this project the contracts live in Domain, as in our course. Many Clean Architecture projects put them in Application instead. Both respect the dependency rule.
 
### Shared types
 
Two small types sit in `Domain/Common` because the contracts above use them:
 
- **`OrderExpression<TEntity>`** is one sort key that knows how to apply itself to a query. Its implementation is generic over the key type (`TOrderKey`), so `p => p.Price` stays a `decimal` key. Storing keys as `Expression<Func<T, object>>` would box value types and rely on EF removing the conversion, which is a provider detail rather than a guarantee. It needs only `System.Linq`, so Domain stays free of EF Core.
- **`PagedResult<T>`** holds `Items`, `PageNumber`, `PageSize` and `TotalCount`, plus a `Map` method to convert the items. The repository contract returns it.
 
### Baskets
 
`CustomerBasket(Id, Items)` and `BasketItem(ProductId, Name, PictureUrl, Price, Quantity)` are immutable records in `Domain/Baskets`. For a guest, the basket `Id` is the Guid the client made up; for a logged-in user it is the user's id. They are not EF Core entities. A basket is a short-lived document stored as JSON in Redis, so it has no `BaseEntity`, no audit dates and no soft delete, and it never enters `StoreDbContext`. The rules (quantity limits, no duplicates) are checked in the service, where user input arrives.
 
Each item keeps the name, picture and price as they were when it was added, so one read returns everything needed to draw the cart, with no join back to SQL. The price can age, so the order module must read the current price from the database when it creates an order. The ID is a `Guid`: the `{id:guid}` route constraint checks it, and a client cannot put odd characters into a Redis key.
 
**`BasketKey`** says whose basket is meant: a C# 15 union of `GuestBasketKey(Guid BasketId)` and `UserBasketKey(Guid UserId)`. The kind is part of the stored key, so a guest who sends a user's id reaches an empty guest basket, never that user's. Every `switch` over it must handle both cases, so a third kind of key cannot be added without the compiler pointing at each place to update.
 
**`IBasketRepository`** (`GetAsync`, `SaveAsync` with a time to live, `DeleteAsync`, all taking a `BasketKey`, and `MergeAsync`) is a separate contract and not part of `IUnitOfWork`. The unit of work commits one SQL transaction, and Redis cannot join it, so putting baskets there would suggest a guarantee that does not exist.
 
### Payments
 
**`IPaymentGateway`** (`Domain/Payments`) is the port to the payment provider, in the same style as `IIdentityService`. It has `CreateIntentAsync`, `GetIntentAsync`, `CancelIntentAsync`, `RefundAsync` and `ReadWebhook`. Its answers are plain Domain types: `GatewayIntent` (id, client secret, `GatewayIntentStatus`), `GatewayRefund` (id, `GatewayRefundStatus`) and `PaymentEvent` (event id, `PaymentEventKind`, payment intent id). Nothing in Domain knows the word Stripe. Two exceptions mark the failures the caller must tell apart: `PaymentRejectedException` (the provider refused the request, so retrying is pointless) and `InvalidWebhookException` (a bad signature or body).
 
### Identity
 
The accounts follow the same rule as everything else: Domain says what it needs, Infrastructure answers with a library. `Domain/Identity` holds plain types and no ASP.NET Core Identity reference.
 
- **`UserAddress`** is one of a user's saved addresses (first and last name, street, city, country, at most 50 characters each). A user can keep up to `MaxPerUser` (10), and exactly one is the default (`IsDefault`); `CreatedAt` picks the successor when the default is deleted. It has private setters and `Create` / `Update` / `MakeDefault` / `ClearDefault` methods that validate, like `Product`. It is not a `BaseEntity`: soft delete and audit dates belong to the catalog context, and an address is personal data that should really be deleted with its user. It stores only a `UserId`, so Domain does not depend on the Identity user type. `NormalizedKey` is the address with each field trimmed, repeated spaces collapsed and upper-cased, refreshed by `Update`; two addresses of one user with the same key are the same address, and `BuildKey` is public so `AuthService` compares with the same rule.
- **`UserAccount`** is the user as the rest of the solution sees them (id, email, display name, phone, roles), with no password hash. **`NewUser`** and **`AccessToken`** are the other two small records that cross the boundary.
- **`IIdentityService`** is the port: find a user, register, check a password, and read, add, update and delete addresses. Roles are not separate calls: they come inside `UserAccount.Roles`. Expected outcomes are values (`RegistrationResult` is a union of a `UserAccount` or a `RegistrationFailure`, so the compiler makes `AuthService` handle both; `PasswordCheck` stays an enum because its outcomes carry no data), not exceptions.
- **`ITokenGenerator`** creates the access token. Application does not know it is a JWT.
- **`AuthClaims`** and **`Roles`** are constants for the claim names (`sub`, `email`, `name`, `role`) and the role names (`SuperAdmin`, `Admin`, `Customer`). The code that writes the token and the code that reads it share them, so a typo cannot make them disagree.
 
## 3. Infrastructure layer
 
Infrastructure is where the outside world lives: the database, Redis, accounts and the payment provider. It implements the Domain contracts using EF Core and SQL Server. Its classes are `internal sealed`, so the rest of the solution can only reach them through interfaces. It references only Domain.
 
### The database model
 
**`StoreDbContext`** is EF Core's session with the database. It already behaves like a repository plus a unit of work: each `DbSet<T>` is a table, and `SaveChangesAsync` writes every tracked change in one transaction. The constructor receives `DbContextOptions` (provider and connection string) and passes it to the base class. The `DbSet` properties use `=> Set<T>()` so they are never null. `OnModelCreating` builds the model by calling `ApplyConfigurationsFromAssembly`, which finds every `IEntityTypeConfiguration<T>` class automatically, so a new entity's configuration is picked up without editing the context.
 
**Entity configurations (Fluent API).** Mapping rules live here, not as attributes like `[MaxLength]` on entities, which keeps the Domain free of EF Core. What each line does:
 
- `HasMaxLength(n)`: a bounded `nvarchar(n)` column instead of `nvarchar(max)`. I do not use `IsUnicode(false)`: it would make the column `varchar`, which is smaller but cannot store Arabic product names.
- `HasPrecision(18, 2)`: a decimal with 18 digits and 2 after the point, so prices are not rounded or truncated silently.
- `HasOne(...).WithMany(...).HasForeignKey(...)`: defines the one-to-many relationship and which property holds the key.
- `OnDelete(DeleteBehavior.Restrict)`: by default, deleting a brand would cascade and delete all its products. Restrict blocks that.
- `HasIndex(...).IsUnique().HasFilter("[IsDeleted] = 0")`: no two active brands share a name, while soft-deleted rows can repeat names.
 
**The soft-delete query filter.** `ApplySoftDeleteFilters` loops over every root entity type that implements `IAuditableEntity` (`BaseType == null` skips derived types, which inherit the filter) and builds `e => !e.IsDeleted` with expression trees. Expression trees are needed because the code runs once for many types, so a normal lambda with a known type cannot be written. Every query, including projected ones, now hides deleted rows automatically. `IgnoreQueryFilters()` opts out, and the seeder uses it.
 
**The interceptor.** `AuditableEntityInterceptor` hooks into `SaveChanges` and runs just before EF writes. It solves the "someone forgot to set the date" problem by doing it in one place:
 
- **Added:** sets `CreatedAt`.
- **Modified:** marks `CreatedAt` as not modified (so `Update()` cannot overwrite the original date) and sets `UpdatedAt`.
- **Deleted:** switches the entry to `Modified` and calls `MarkAsDeleted()`, turning every `Remove` into a soft delete.
 
Both `SavingChanges` and `SavingChangesAsync` are overridden so sync and async saves behave the same. It uses `TimeProvider` instead of `DateTime.UtcNow` so tests can supply a fake clock, and `DateTimeOffset` so the stored value carries its offset. Limit: `ExecuteUpdate` and `ExecuteDelete` bypass the change tracker, so the interceptor never sees them.
 
**Migrations.** A migration is a C# file describing a schema change (create table, add column). EF compares our model with the last snapshot and generates it. The `Design` package supplies the tooling, and `dotnet ef` (or `Add-Migration` with the `Tools` package) runs it. Migrations beat `EnsureCreated` because they change an existing database without dropping it, and they are versioned in Git. EF records applied ones in the `__EFMigrationsHistory` table, and `MigrateAsync()` applies the missing ones. The migrations live in Infrastructure, where the context is, while the startup project (API) supplies configuration.
 
### Repository, evaluator, unit of work
 
**`GenericRepository<TEntity, TKey>`** implements the Domain contract on top of `DbSet`:
 
- `FindAsync([id!], ct)` passes the key as an array. Writing `FindAsync(id, ct)` would treat `ct` as a second key value and throw at runtime.
- Entity reads use `AsNoTracking()`: EF skips change tracking for data that will not be modified, which saves memory and time. Projected reads need no such call because DTOs are never tracked.
- `ToListAsync` runs the query inside the repository, so no half-built `IQueryable` leaks to other layers.
- `CountAsync` applies only the filters, with no includes, ordering or paging, so nothing is joined or sorted just to count.
- `GetPagedAsync` runs the count and then the page, one after the other, because one `DbContext` cannot run two queries at the same time. It derives the page number as `Skip / Take + 1`, which is exact because `Skip = (page - 1) * Take`. The two queries are separate, so a row added in between can leave `TotalCount` off by one for that response, which is normal for offset paging.
 
**`SpecificationEvaluator`** turns a specification into a query, in this order:
 
1. **Criteria:** each filter with `Where`.
2. **Includes:** each path with `Include(string)` (entity reads only).
3. **Ordering:** the first key with `OrderBy`, the rest with `ThenBy`, then `Id` as a final tie-breaker. A paged query with no ordering at all gets `ORDER BY Id`.
4. **Paging:** `Skip` and `Take`.
5. **Projection** (projected path only): `Select(spec.Selector)`. It comes last, so sorting and paging work on entity columns, and no includes are needed because EF joins on its own for whatever the selector touches.
 
The tie-breaker matters because SQL promises no row order without `ORDER BY`, and rows with equal sort values may come back in a different order on each query. With paging, that makes a row appear on two pages or on none. A unique key as the last sort key removes every tie.
 
LINQ queries are **deferred**: building them runs nothing, and SQL is sent only when `ToListAsync`, `FirstOrDefaultAsync` or `CountAsync` is called.
 
**`UnitOfWork`** creates repositories on demand and caches them in a `Dictionary<Type, object>` keyed by the entity type, so every call in one request shares the same repository and the same `DbContext`. It is registered as scoped, one instance per request. A plain `Dictionary` is correct here: a scoped object is used by one request at a time, and `DbContext` itself is not thread-safe, so protecting only the dictionary (`ConcurrentDictionary`, or a lock) would add cost without making parallel use safe.
 
### Redis and the basket
 
Redis is an in-memory key-value store with built-in expiry. It fits a basket because the data is temporary, changes often, has no relations and must be fast. Locally it runs from `docker-compose.yml` (`redis:8-alpine`, port 6379). The connection string is `ConnectionStrings:Redis`. In production it carries a password and TLS, so it belongs in user secrets or an environment variable.
 
- **One `IConnectionMultiplexer`, registered as a singleton.** It is thread-safe and carries all commands over a few shared connections. Creating one per request would waste a connection handshake each time and exhaust sockets. `AbortOnConnectFail = false` lets the API start when Redis is down, and the client reconnects in the background. Only basket calls fail until Redis returns.
- **`RedisBasketRepository`** (`internal sealed`, singleton) stores each basket as one JSON string under `basket:guest:{id:N}` for a guest and `basket:user:{id:N}` for a user (chosen by a `switch` over the `BasketKey` union, so the two formats can never collide) (`JsonSerializerDefaults.Web`, so camelCase). One `GET` or `SET` is one round trip. A Redis hash would allow changing one item, but every write replaces the whole basket, so it would only add commands.
- **`MergeAsync` is one Redis transaction.** It saves the merged basket under the user key and deletes the guest key together, but only if the guest key still exists (`Condition.KeyExists`). A retry or a second tab finds it gone, the transaction is skipped and nothing is added twice. It touches two keys, so it needs one Redis server (a cluster would need the keys in one hash slot).
- **`SET` carries the expiry** in the same command. It is atomic, so a key can never exist without a time to live.
- **Last write wins.** Two tabs saving at once keep the later one. A version number checked on write would be the fix if that ever mattered.
- **`WaitAsync(ct)`.** Redis commands take no `CancellationToken`, so the caller stops waiting when the client disconnects. The command still finishes in Redis, which is harmless here.
- **`AddCaching`** registers the second Redis user, the L2 of HybridCache (section 6): `AddStackExchangeRedisCache` on the same multiplexer, with `InstanceName = "ecommerce:"` so its keys stay apart from baskets, and `AddHybridCache` with a 64 KB payload limit.
 
### The identity context
 
Users and roles have their own `AppIdentityDbContext` in the same database. They change for different reasons than the catalog, are migrated on their own, and could move to another database later without touching products.
 
- **Guid keys.** `AppUser : IdentityUser<Guid>` and `IdentityRole<Guid>`, like every other id here. `AppUser` adds a `DisplayName`.
- **Its own schema and history table.** `HasDefaultSchema("identity")` puts `AspNetUsers`, `AspNetRoles` and the other tables in the `identity` schema, and `MigrationsHistoryTable("__EFMigrationsHistory", "identity")` gives it its own list of applied migrations. Two contexts sharing one history table would each see the other's migrations as unknown.
- **Separate migration folders.** The identity migrations are in `Identity/Migrations` (`--output-dir`), the catalog ones in `Data/Migrations`. Every `dotnet ef` command now needs `--context`.
- **`StoreDbContext` applies only its own configurations.** `ApplyConfigurationsFromAssembly` scans a whole assembly, so both contexts pass a namespace filter. Without it the catalog context would add `AppUser` to its model and its next migration would create user tables in `dbo`.
- **`AddIdentityCore`, not `AddIdentity`.** The full version adds cookie authentication and UI pieces. An API that issues JWTs needs only `UserManager`, the stores and roles. The options: unique email, passwords of at least 8 characters with a digit, a lowercase and an uppercase letter, and lockout for 5 minutes after 5 failed attempts.
- **`IdentityService`** (`internal`) implements `IIdentityService` with `UserManager`. It counts failed logins and locks the account, and creates a user with the `Customer` role (deleting the user again if the role cannot be assigned). Address changes that touch the default run in one transaction: the old default is cleared and saved first, then the new one is set, so the filtered unique index never sees two defaults. Every address query filters by `UserId`, so one user cannot reach another's address.
- **`JwtSettings`** reads `Jwt:Issuer`, `Jwt:Audience`, `Jwt:Key` and `Jwt:ExpiryMinutes` and throws at startup if one is missing or the key is shorter than 32 characters, so a mistake stops the app at once. It is a class, not a record, because a record's `ToString` would print the key. **`JwtTokenGenerator`** (a singleton, the signing credentials are built once) signs an HS256 token with `JsonWebTokenHandler`.
- **Roles come from a migration.** `RoleConfiguration` uses `HasData` with fixed ids, so `SuperAdmin`, `Admin` and `Customer` exist in every environment. The optional `IdentitySeeder` creates a first superAdmin in Development only, from the user secrets `Seed:SuperAdminEmail` and `Seed:SuperAdminPassword`.
 
### Seeding
 
`DataSeeder` loads initial data (6 brands, 4 types, 13 products, 4 delivery methods) so the API has something to return.
 
- **JSON files** are copied next to the build output by `<None Update="..." CopyToOutputDirectory="PreserveNewest" />`. They are separate files, not embedded in the DLL, and are read through `AppContext.BaseDirectory`.
- **Seed records** (`LookupSeed`, `ProductSeed`) exist because the JSON does not match the entities. Entities have private setters and constructors that the deserializer cannot use, and the JSON refers to brands by position (`BrandId: 2`), not by GUID. Reading into plain records, then calling `Create(...)`, keeps the entity validation in force.
- **Position, then name, then GUID:** position `2` in `brands.json` gives the name `ZARA`, and a dictionary of name to ID from the database gives its real GUID.
- **Order matters:** brands and types first, because products have foreign keys to them. Each step saves before the next, so the next step can query the saved rows.
- **`AnyAsync` guard per table** (with `IgnoreQueryFilters`) makes seeding idempotent: restarting adds nothing, and soft-deleted rows still count as existing.
- **`JsonSerializerOptions` is `static readonly`:** creating it is expensive and it caches metadata, so one shared instance is faster. `PropertyNameCaseInsensitive` lets `"Name"` match `Name` and `name`.
- **Migration runs before seeding, in development only:** changing the schema and adding data are separate jobs, and production databases should be migrated deliberately during deployment.
- **`DatabaseInitializer.InitializeDatabaseAsync`** lives in Infrastructure as an extension on `IServiceProvider`, and `Program.cs` calls `app.Services.InitializeDatabaseAsync()`. So the API never touches EF Core types, and `IDataSeeder` can stay `internal`.
 
### Registration (`AddInfrastructure`)
 
- `AddSingleton(TimeProvider.System)`: the real clock, replaceable in tests.
- `AddScoped<AuditableEntityInterceptor>()`: scoped so it can later receive the current user.
- `AddDbContext<StoreDbContext>((serviceProvider, options) => ...)`: the overload with `serviceProvider` lets it resolve the interceptor from the container. `UseSqlServer(...)` picks the provider and reads `ConnectionStrings:DefaultConnection`.
- `AddScoped<IUnitOfWork, UnitOfWork>()` and the seeder: an interface mapped to its implementation.
- `AddRedis(configuration)`: the multiplexer and `IBasketRepository`. `AddCaching()`: the Redis L2 and HybridCache. Both are `internal` extension methods in `Infrastructure/Redis` and `Infrastructure/Caching`.
- `AddIdentityModule(configuration)`: `AppIdentityDbContext` with its own history table, `AddIdentityCore` with the password and lockout options, `JwtSettings`, `JwtTokenGenerator`, `IdentityService` and `IdentitySeeder`.
- `AddPayments(configuration)`: `StripeSettings` (fails at startup without the keys), one `StripeClient` (a singleton that reuses its HTTP connections) and `StripeGateway` as the scoped `IPaymentGateway`. It is an internal extension in `Infrastructure/Payments`, like `AddRedis`. Only this project references the `Stripe.net` package.
 
In the connection string, `Server=.\SQLEXPRESS` is the local SQL Express instance, `Trusted_Connection=True` uses my Windows login instead of a password, and `TrustServerCertificate=True` skips certificate validation (acceptable on a development machine only).
 
## 4. Application layer
 
Application holds the use cases: what the system does, such as "get a product by ID". It uses Domain entities and contracts, and knows nothing about SQL or HTTP. Files are grouped by feature (`Products/`), with shared pieces in `Common/`, so everything for one feature sits together and a folder such as `Orders/` or `Payments/` is self-contained.
 
### The Result pattern with a union
 
**The problem.** A method such as `GetProductById` can fail in expected ways (product not found). Throwing an exception for that is slow, hides the failure from the method signature, and forces callers to guess what to catch. The Result pattern returns the outcome as a value instead.
 
**`Error`** is a record with a `Code` (stable and machine-readable, like `Product.NotFound`), a `Description` (readable) and an `ErrorType` (`Failure`, `Validation`, `NotFound`, `Conflict`, `Unauthorized`). The type says what kind of problem it is, and the API layer decides what that means in HTTP (404, 400, 409, 401), so Application never mentions status codes. A record gives value equality and a short declaration, and `sealed` prevents inheritance.
 
**`public union Result<T>(T, Error) where T : notnull;`** is a C# 15 union: a value that is exactly one of the listed cases. A method returning `Result<ProductDto>` must give either a `ProductDto` or an `Error`, and the compiler converts either one implicitly, so `return ProductErrors.NotFound;` and `return dto;` both compile. A `switch` over the union is checked for exhaustiveness: forget a case and you get a warning. `where T : notnull` stops `T` from being a nullable type, which would blur "has a value" with "is null". The non-generic `Result(Success, Error)` serves operations with no data to return (deleting a basket), with `Success` as an empty marker type.
 
A default-initialized union contains nothing, and a `switch` over it throws. So always return a real value or an `Error`.
 
**Exceptions versus Result.** Exceptions remain for programmer mistakes and truly unexpected failures (database down), which the API's global handler catches. Result is for outcomes the business expects, including invalid user input.
 
**`ProductErrors`**, **`PagingErrors`** and **`BasketErrors`** are static classes of pre-built `Error` values, so the same code and message are never retyped in different places.
 
### DTOs and projection
 
**DTOs** (`ProductDto`, `ProductBrandDto`, `ProductTypeDto`) are the shapes sent to clients. Returning entities directly would expose internal fields (audit columns, `IsDeleted`), tie the public API to the database layout, and risk serialization loops through navigation properties. `ProductDto` flattens brand and type to names, which is what a client displays. All three are immutable `record`s, concise and safe to share.
 
**Projection instead of a mapper.** Loading entities and then copying them into DTOs (which I did first with AutoMapper, then Mapster) reads every column of three tables, including audit fields and whole brand and type rows, only to use two names. Instead, each specification carries a `Selector` expression, and EF Core translates it into a `SELECT` of just the columns the DTO needs, with the joins inferred from `p.Brand.Name`. No entities are created or tracked.
 
`ProductProjections.ToDto(baseUrl)` builds the expression for `ProductDto`:
 
- The selector calls the record's constructor, so the DTO is built from exactly the columns it needs.
- Brand and type names come from navigation properties.
- `PictureUrl` is built inside the query: the base URL plus the stored public ID. The base URL is a captured variable, which EF sends as a SQL parameter.
- The expression must be translatable to SQL, so it cannot call arbitrary methods. I assume Cloudinary public IDs do not start with `/`, because a slash-trimming helper cannot run in SQL.
- The entity property is still called `PictureUrl`, but it holds only the public ID. The full URL exists only in the DTO.
- `PictureUrlSettings` is a singleton record read from `Cloudinary:BaseUrl`. One rule works in every environment: only configuration changes, not the data in the database.
 
I moved off AutoMapper because it became commercially licensed, and then dropped the mapper from the read path entirely. Entities are built through `Create` factories, so writes do not need a mapper either. Mapster's `ProjectToType` is a library version of the same idea.
 
### Specifications
 
**`BaseSpecification<TEntity, TKey>`** is the builder every specification derives from. The file holds two classes: this one, and the projected `BaseSpecification<TEntity, TKey, TResult>`. The builder types (`BaseSpecification`, `IIncludeBuilder` and its helpers) are `internal`. Its protected methods:
 
| Need | Method |
| --- | --- |
| Filter | `AddCriteria(expr)`. Call it several times, and the filters combine with AND. One filter can also go in the constructor |
| Related data | `AddInclude(p => p.Brand)`, then `ThenInclude(...)` for deeper levels |
| Ordering | `AddOrderBy` or `AddOrderByDescending`, then `AddThenBy` or `AddThenByDescending` |
| Paging | `ApplyPaging(pageNumber, pageSize)` |
 
**Includes.** `AddInclude` returns an `IIncludeBuilder<TProperty>`, and `ThenInclude` exists only as an extension on that builder. So `ThenInclude` cannot be written without an `Include` before it: the compiler enforces the rule. There are two overloads, as in EF Core, one for reference navigations and one for collections, where the lambda starts from the element type. Under the hood the lambdas become string paths (`o => o.Items` then `i => i.Product` gives `"Items.Product"`) through `IncludePathResolver`, and the evaluator calls `Include(string)`. EF Core's own `ThenInclude` types cannot be used here because Application must not reference EF Core. The one thing the compiler cannot check is whether a property is really a navigation. EF reports that when the query runs. No current read uses includes, because all of them are projected and EF joins on its own. They are ready for write paths.
 
**Ordering.** Keys are stored as a list. Calling `AddOrderBy` again replaces the primary sort, like LINQ. `AddThenBy` before `AddOrderBy` throws `InvalidOperationException`. The methods are generic over the key type, which avoids boxing.
 
**Paging.** Page numbers are 1-based, as they appear in the URL. `ApplyPaging` throws for a page number or size below 1 and uses `checked` arithmetic, because those are programmer mistakes. User input is validated earlier, in the service.
 
**Projection.** `BaseSpecification<TEntity, TKey, TResult>` adds the selector through its constructor.
 
The product specifications:
 
- `ProductListSpecification`: filters (brand, type, name search, price range), a sort option (`ProductSort`: name or price, ascending or descending), paged. Price sorts add the name as a second key, and the evaluator adds the `Id` last, so equal values keep a stable order across pages.
- `ProductByIdSpecification`: one product.
- `BrandsSpecification` and `TypesSpecification`: ordered by name.
 
### Services
 
**`ProductService`** is the use case class. It receives `IUnitOfWork` and `PictureUrlSettings`, builds a specification, asks the repository for DTOs and returns a `Result`. It never touches `DbContext`.
 
- `GetAllAsync(ProductQuery query)` validates the paging input and the filters (`ProductQueryErrors`), maps the `sort` text to `ProductSort` through a fixed, case-insensitive whitelist (`ProductSortOptions`, an unknown value is `Product.InvalidSort`, a 400), builds the specification, calls `GetPagedAsync`, and returns a `PagedResult<ProductDto>`. The count uses the same filters, so `totalCount` describes the filtered list. An unknown brand or type gives an empty list, not a 404.
- `GetByIdAsync` returns `ProductErrors.NotFound` when the repository gives `null`.
- `GetAllBrandsAsync` and `GetAllTypesAsync` return the ordered lists.
 
It is `internal` with only the interface public, and scoped because it depends on the scoped unit of work.
 
**Validating paging input.** `PagingErrors.Validate` returns a validation `Error` (so HTTP 400) when the page number is below 1, when the page size is not between 1 and `MaxPageSize`, or when the page number is so large that `(page - 1) * size` would overflow an `int`. A page above 1 that comes back empty is `Paging.PageOutOfRange`. I reject bad input instead of silently clamping it, for three reasons: a clamp hides client bugs (`pageNumber=0` would quietly work), it would be inconsistent with rejecting pages past the end, and the error message tells the client the limit. `MaxPageSize` is a private constant in `ProductService`, currently 10, while the endpoint's default `pageSize` is 5. It returns a `Result` instead of throwing because bad input is expected, and an exception would become a 500.
 
### Baskets and the product lookup
 
**`BasketService`** has four operations: `GetAsync`, `UpdateAsync` and `DeleteAsync` (the same for guests and users: the `BasketKey` says whose basket, and picks the lifetime) and `MergeAsync`.
 
- **The client sends only `productId` and `quantity`.** The server reads name, picture and price from the catalog, so a client cannot set its own price.
- **`UpdateAsync` replaces the whole basket** (the endpoint is `PUT`, so repeating a request gives the same result, and removing an item means leaving it out). It validates first, with cheap checks before any cache or database call: at most 5 products, quantity 1 to 10, no duplicate products. Duplicates are rejected and not merged, the same reasoning as rejecting bad page numbers instead of clamping them.
- **A missing product is a validation error (400)**, not a 404: the URL is fine, and the body refers to something that does not exist.
- **Reading a basket that does not exist returns an empty basket** and writes nothing. Deleting one that does not exist is `Basket.NotFound` (404).
- **The product lookups run one after another.** They share one scoped `DbContext`, which cannot run two queries at once, so `Task.WhenAll` would throw.
- **`MergeAsync(userId, guestBasketId)`** moves a guest basket into the user's basket, called by the client right after login or register (`POST /baskets/me/merge`). Same product in both: quantities add, capped at 10. Different products: the account's items first, then the guest's. At most 5 products: the account's items win and the guest's extras come back in `LeftOutProductIds`. Every line is priced again from the catalog, and a product that no longer exists is left out, not an error. If there is no guest basket (never saved, expired, empty, or already merged) it returns the account basket unchanged. The merge is in `BasketService`, not `AuthService`, so identity stays unaware of baskets.
- **`BasketSettings`** holds two lifetimes: `Basket:GuestTimeToLiveDays` for guests (7 by default) and `Basket:UserTimeToLiveDays` for users (30 by default), restarted on every write. Both must be at least 1 or the app refuses to start.
 
**`IProductLookup`** (`internal`) finds one product as a `ProductDto`. `ProductLookup` runs the projected `ProductByIdSpecification`, and `CachedProductLookup` wraps it with HybridCache (section 6). `BasketService` only knows the interface, so caching was added without changing it. `CacheTags.Catalog` (in `Common/Caching`) is the one shared tag name.
 
### Identity
 
`Application/Identity` holds the account use cases and knows nothing about `UserManager` or JWT libraries.
 
- **`IAuthService`** (public) and **`AuthService`** (`internal`): register, login, email exists, current user, and the address book (list, create, update, delete). The address rules live here: the first address is the default, `isDefault: true` promotes an address, deleting the default promotes the newest remaining one, ten at most, someone else's id is a 404, and saving the same address twice (ignoring case and extra spaces, recipient included) is `Address.Duplicate`, 409. It depends on the two Domain ports, so it can be tested with fakes and no database.
- **Decisions live here.** A taken email is a 409, a wrong password is a 401, five wrong passwords give `Auth.LockedOut`, and an unknown email gives the same `Auth.InvalidCredentials` as a wrong password, so the endpoint cannot be used to find out which emails have accounts. The address is checked again here because `UserAddress` throws on bad input and a throw would become a 500.
- **`AuthErrors`** are shared `Error` instances, like `ProductErrors`.
- **DTOs** (`RegisterRequest`, `LoginRequest`, `AuthResponse`, `UserDto`, `AddressRequest`, `AddressDto`) carry DataAnnotations (`Required`, `EmailAddress`, `StringLength`). They describe the shape of the input and are checked by an endpoint filter. On records they need `[property: ...]`, or the attribute lands on the constructor parameter and the validator never sees it. Rules that need the account store (password strength, a taken email) are Identity's job and come back as `Error`s.
- **`/me` returns a profile, not a new token.** Issuing a token from another token with no check would be a refresh token in disguise.
 
### Registration (`AddApplication`)
 
It reads `Cloudinary:BaseUrl` (and throws at startup if it is missing, so the mistake shows at once instead of on the first request), registers `PictureUrlSettings` as a singleton, maps `IProductService` to `ProductService` as scoped, reads `Basket:GuestTimeToLiveDays` and `Basket:UserTimeToLiveDays` into a singleton `BasketSettings`, and registers `ProductLookup` and `CachedProductLookup` (as `IProductLookup`) and `BasketService`. It depends only on the small `IServiceCollection` and `IConfiguration` abstractions, not on the web framework.
 
`IAuthService` is mapped to `AuthService` as scoped, `IOrderService` to `OrderService` as scoped (section 8), and `IPaymentService` to `PaymentService` plus `PaymentExpiryService` as scoped, with `PaymentSettings` read from `Payments:*` as a singleton (section 9).
 
**Alternative worth knowing.** Projection in specifications already removes the over-fetching that was the main reason for a separate read model. A query service (an interface in Application, queries in Infrastructure) becomes worth it when reads cross several aggregates or need raw SQL, and it is the first step toward CQRS (separate read and write models). It was discussed but not applied.
 
## 5. API layer
 
The API is the web edge and the runnable host. It receives HTTP, calls Application services, and turns results into JSON. It also holds the composition root.
 
### Minimal APIs and endpoint classes
 
**Minimal APIs versus controllers.** Controllers are classes with attributes and a base class, and MVC machinery (model binding, filters, views support) runs around them. Minimal APIs map a route straight to a function, which is lighter and faster to start, and the code reads like a route table. I kept structure by grouping routes into classes.
 
**`IEndpoint`** has one method, `MapEndpoint(IEndpointRouteBuilder app)`. Each feature implements it (`ProductEndpoints`), so adding a feature means adding a class, not editing `Program.cs`.
 
**`AddEndpoints`** scans the assembly with reflection for non-abstract classes implementing `IEndpoint` and registers each (`TryAddEnumerable` prevents duplicates). **`MapEndpoints`** resolves them all and calls `MapEndpoint`. Endpoints are transient because they hold no state.
 
**`ProductEndpoints`.** `app.MapGroup("products")` gives all routes a shared prefix, and `WithTags` groups them in Swagger. `MapGet("{id:guid}", ...)` maps a route where `:guid` is a route constraint: a value that is not a GUID does not match, so `/products/brands` can never be read as an ID. The handlers are `static` methods that ask for what they need as parameters: the service (from DI), the `Guid id` (from the route), a `ProductQuery` (the whole query string, bound with `[AsParameters]`: `pageNumber` and `pageSize` with defaults 1 and 5, plus the optional filters and sort), and a `CancellationToken` (tied to the request, set when the client disconnects). `WithSummary` and `Produces<T>(status)` describe each route for Swagger, including the 400 for bad paging input. They are required because the handlers return `IResult`, which hides the body type. The products group calls `CacheOutput("Catalog")` once, so every product route is cached (section 6). The basket and auth groups are not cached and carry `Cache-Control: no-store` (see the endpoint filters below).
 
| Method | Route | Returns |
| --- | --- | --- |
| GET | `/api/v1/products?pageNumber=1&pageSize=5` | A page of products, with optional filters and sorting (below) |
| GET | `/api/v1/products/{id}` | One product, or 404 |
| GET | `/api/v1/products/brands` | All brands |
| GET | `/api/v1/products/types` | All types |
| GET | `/api/v1/baskets/{id}` | A basket, empty if none exists yet |
| PUT | `/api/v1/baskets/{id}` | Replaces the basket with the items sent (400 for invalid items) |
| DELETE | `/api/v1/baskets/{id}` | Deletes the basket, or 404 |
| GET | `/api/v1/baskets/me` | The logged-in user's basket, empty if none. Needs a token |
| PUT | `/api/v1/baskets/me` | Replaces the user's basket. Needs a token |
| DELETE | `/api/v1/baskets/me` | Deletes the user's basket, or 404. Needs a token |
| POST | `/api/v1/baskets/me/merge` | Moves a guest basket (`guestBasketId`) into the user's; returns the basket and `leftOutProductIds`. Safe to repeat. Needs a token |
| POST | `/api/v1/auth/register` | Creates an account and returns a token (409 if the email is taken) |
| POST | `/api/v1/auth/login` | Returns a token (401 for wrong credentials or a locked account) |
| GET | `/api/v1/auth/email-exists?email=` | `true` or `false` |
| GET | `/api/v1/auth/me` | The logged-in user. Needs a token |
| GET | `/api/v1/auth/addresses` | The user's addresses, default first. Needs a token |
| POST | `/api/v1/auth/addresses` | Adds an address (the first is the default; at most 10; 409 for a duplicate). Needs a token |
| PUT | `/api/v1/auth/addresses/{id}` | Replaces an address; `isDefault: true` makes it the default. 404 for an id that is not yours, 409 if it would equal another address. Needs a token |
| DELETE | `/api/v1/auth/addresses/{id}` | Deletes an address; deleting the default promotes the newest remaining one. Needs a token |
 
**Query parameters of the product list.** All are optional and combine with AND.
 
| Parameter | Meaning |
| --- | --- |
| `pageNumber`, `pageSize` | Paging (defaults 1 and 5, page size at most 10) |
| `brandId`, `typeId` | Only products of that brand or type |
| `search` | Name contains the text (up to 100 characters) |
| `minPrice`, `maxPrice` | Inclusive price range; not negative, min not above max |
| `sort` | `nameAsc` (default), `nameDesc`, `priceAsc`, `priceDesc` |
 
Example: `/api/v1/products?brandId=...&minPrice=100&sort=priceDesc`. Invalid values return the standard 400 envelope (`Product.InvalidPrice`, `Product.InvalidPriceRange`, `Product.SearchTooLong`, `Product.InvalidSort`).
 
**Testing by hand.** `Products.http` holds one request per route. A request variable captures a product id from the list response and reuses it in the by-id request, and extra requests cover paging, every filter and sort option, combined queries, a cache check, and the error cases (page 0, a page size over the maximum, a page past the end, invalid prices, an unknown sort, malformed values, a non-GUID id). `Baskets.http` does the same for baskets: a save, a read, the three validation errors and a repeated delete.
 
### Versioning
 
A public API is a contract: changing a response shape breaks existing clients. Versioning lets `/api/v1/...` keep working while `/api/v2/...` evolves.
 
- **`AddApiVersioning`** with `UrlSegmentApiVersionReader`: the version is read from the path (`v{version:apiVersion}`).
- **`DefaultApiVersion = 1` and `AssumeDefaultVersionWhenUnspecified`:** a request without a version is treated as v1.
- **`ReportApiVersions`:** responses carry an `api-supported-versions` header, which you can see in Swagger.
- **`NewApiVersionSet().HasApiVersion(1)`** declares the supported versions, and `WithApiVersionSet` attaches it to the route group.
- **`AddApiExplorer` with `GroupNameFormat = "'v'V"` and `SubstituteApiVersionInUrl`:** makes Swagger show `/api/v1/products` instead of a literal `{version}` placeholder.
 
### Unified responses
 
Every reply has the same shape, so clients write one parser: `success`, `data` or `error`, an optional `message`, and `meta`.
 
**`ApiResponse<T>` is a union of `SuccessResponse<T>` and `ErrorResponse`.** A reply is one or the other, never both, and a `switch` over it is exhaustive. I never serialize the union itself. I unwrap it and write the case record, because JSON union support in .NET is new and cannot tell apart cases that are all objects.
 
- **`success`** is a read-only property that is always `true` or `false`. `[JsonPropertyOrder(-1)]` puts it first in the JSON.
- **`ErrorResponse.StatusCode`** carries the HTTP status to the writer and is marked `[JsonIgnore]` so it is not part of the body.
- **`ApiError`** holds `Code`, `Description` and optional validation `Details` (one entry per invalid field).
- **`ApiMeta`** holds the `TraceId`, which ties a client's failed request to our server logs, and optional `PaginationMeta`.
- **`ConfigureHttpJsonOptions` with `WhenWritingNull`:** omits null fields, so success replies carry no `error`, failures carry no `data`, and non-paged replies carry no `pagination`. Property names are camelCase by default.
 
**`ApiResult<T>`** implements `IResult`, ASP.NET's interface for "something that can write itself to the response". Its `ExecuteAsync(HttpContext)` gets the trace ID from `Activity.Current` (falling back to `TraceIdentifier`), converts the application `Result<T>` into an `ApiResponse<T>`, maps `ErrorType` to a status code (`Validation` 400, `NotFound` 404, `Conflict` 409, anything else 500), and writes JSON. The extension `ToApiResult()` makes each endpoint a single line. This is the only place where application errors meet HTTP.
 
**Paged replies.** A second `ToApiResult` overload accepts `Result<PagedResult<T>>` (C# picks it because it is the more specific match). It puts the items in `data`, as a plain array like every other list, and the paging details in `meta.pagination`:
 
```json
{
  "success": true,
  "data": [ { "id": "...", "name": "Slim Fit Jeans", "pictureUrl": "...", "price": 350, "productBrand": "ZARA", "productType": "Bottoms" } ],
  "meta": {
    "traceId": "...",
    "pagination": {
      "pageNumber": 1, "pageSize": 5, "itemCount": 5, "totalCount": 13,
      "totalPages": 3, "hasPreviousPage": false, "hasNextPage": true
    }
  },
  "message": "Products retrieved successfully."
}
```
 
`PaginationMeta` validates its inputs and computes `totalPages`, `hasPreviousPage` and `hasNextPage`, so that math lives in one place. `itemCount` is the number of items on this page. It can be lower than `pageSize` on the last page, and it is zero when there are no results. `pageSize` stays the requested capacity, because clients compute offsets and the page count from it.
 
**Replies without data.** `DeleteAsync` returns the non-generic `Result`, so a third `ToApiResult` overload accepts it and reuses `ApiResult<Success>`. The envelope is the same, with an empty `data` object.
 
### Exception handling
 
**`GlobalExceptionHandler`** implements `IExceptionHandler`. It catches anything unexpected, logs the full exception with the method and path (structured logging: `{Method}` and `{Path}` become searchable fields), and returns a 500 in the same unified shape. In Development the description carries the exception message, which saves digging through the console. In every other environment it is a generic sentence, because messages are written for developers and can leak table names, SQL fragments or data values. The `traceId` in the response is what links a client's report to the log entry. `AddExceptionHandler<T>()` registers it, and `UseExceptionHandler()` must be the first middleware so it wraps everything after it. `AddProblemDetails()` stays registered because `UseExceptionHandler()` requires it as a fallback. One rule comes first: if the exception is an `OperationCanceledException` and the request was aborted (`RequestAborted`), the client has gone away, so the handler logs nothing as an error and writes no response. A `BadHttpRequestException` (a query value the framework cannot bind, such as `?brandId=abc`) is logged as information and returned as a 400 `Request.Invalid` with the exception's own status code; in Development the description carries the binding message.
 
**`UseStatusCodePages`** covers responses that have a status but no body, which neither the endpoints nor the exception handler produce: a request that matches no route (such as `/products/abc`, rejected by the `:guid` constraint) or a wrong method. It writes the same envelope with `Request.NotFound`, `Request.MethodNotAllowed` or `Request.Failed`, so clients never receive an empty error. The authentication middleware also writes 401 and 403 with no body, so those get `Auth.Unauthorized` and `Auth.Forbidden` the same way.
 
### Authentication and authorization
 
**Authentication** answers "who is this?", and here it is the JWT bearer middleware: it reads `Authorization: Bearer <token>`, checks the signature, issuer, audience and expiry (with a 30-second tolerance, the default is 5 minutes), and builds the user from the claims. **Authorization** answers "may this user do this?" and runs after it. `AddJwtAuthentication` (in `API/Authentication`) uses the same `JwtSettings` as the token generator, so the two sides cannot disagree about the key. `MapInboundClaims = false` keeps the claim names we issued (`sub`, `role`) instead of ASP.NET's long URL names.
 
`AuthEndpoints` makes register, login and email-exists public and puts `me` and `addresses` in a sub-group with one `RequireAuthorization()`, so a route added there later is protected by default. The user comes from the token (`ClaimsPrincipal.GetUserId()` reads `sub`), never from the URL or body, so a client can only reach its own addresses. A role check is one call: `.RequireAuthorization(AuthorizationPolicies.AdminOnly)`. The policy is registered once in `AddJwtAuthentication` as `RequireRole(Roles.Admin, Roles.SuperAdmin)`, so a new admin route cannot get the rule wrong. The refund route (section 9) uses it.
 
**How roles are checked.** Roles are read once at login (`UserAccount.Roles`), written into the token as `role` claims, and answered by the framework from the claims (`RoleClaimType = "role"`), so a protected request costs no database query and the identity service needs no per-request `GetRoles` call. The trade-off is that a role change applies only after the token expires (60 minutes) or the user logs in again. Methods to read or change another user's roles belong to later admin endpoints.
 
### Endpoint filters
 
An endpoint filter (`IEndpointFilter`) runs before and after a Minimal API handler and can read its arguments or stop the request. It is the Minimal API version of the controller action filter. It runs after authorization and in the order the filters are added.
 
- **`ValidationEndpointFilter<TRequest>`** runs `Validator.TryValidateObject` on the request body and returns the standard 400 with one `ApiValidationError` per invalid field (names in camelCase, like the JSON). Applied with `.WithValidation<RegisterRequest>()` on register, login and the address update.
- **`NoStoreEndpointFilter`** sets `Cache-Control: no-store`, so browsers and proxies never keep tokens, profiles, addresses or baskets. Applied to the whole auth and basket groups with `.NoStore()`.
- **Why the catalog cache is not a filter.** Output caching already varies by parameter, evicts by tag, locks against many requests for one missing entry, and can store in Redis. A filter that stores responses would rebuild all of that, and it could not read the data of an `IResult` that writes itself. So the filters do the jobs the framework does not.
 
### `Program.cs` in order
 
1. `WebApplication.CreateBuilder(args)` loads configuration (`appsettings.json`, the environment-specific file, user secrets in Development, environment variables) and sets up logging and DI.
2. Services are registered: JSON options, versioning, endpoints, Swagger, output caching, `AddApplication`, `AddInfrastructure`, `AddJwtAuthentication`, problem details, the exception handler, and the `UnpaidOrderExpiryWorker` hosted service.
3. `builder.Build()` freezes the container and creates the app.
4. The **middleware pipeline** is built, and order matters because each request passes through it top to bottom: exception handler first, then (development only) database migration, seeding and Swagger, then `UseHttpsRedirection`, then `UseAuthentication` and `UseAuthorization`, then `UseOutputCache`, then `MapEndpoints`. The output cache comes after authorization so a cached response is never served around a protection. The output cache comes after the exception handler so a failure while building a response still becomes the unified 500.
5. `app.Run()` starts the server.
 
Migration and seeding run only in Development, through `app.Services.InitializeDatabaseAsync()`, an extension method in Infrastructure that creates a scope (because `DbContext` is scoped and no request exists at startup) and disposes it with `await using`.
 
### Configuration and images
 
- **`appsettings.json`** holds non-secret settings: logging levels, the connection strings (`DefaultConnection` for SQL Server and `Redis`), the image base URL, `Basket:GuestTimeToLiveDays` (guests) and `Basket:UserTimeToLiveDays` (users), `Jwt` (issuer, audience, minutes), `Caching:OutputCacheStore` (`Memory` or `Redis`), `Payments` (`Currency`, `PendingOrderTimeoutMinutes`, `ExpiryCheckIntervalMinutes`) and `AllowedHosts`.
- **User secrets** (`UserSecretsId` in the `.csproj`) store secrets outside the project folder so they are never committed. Production uses environment variables or a secret store. The JWT signing key is `Jwt:Key` (`Jwt__Key` in the environment); the Stripe keys are `Stripe:SecretKey` and `Stripe:WebhookSecret`; the optional development superAdmin is `Seed:SuperAdminEmail` and `Seed:SuperAdminPassword`. The `dotnet ef` tools start the app, so they need the key too.
- **`launchSettings.json`** defines profiles for local runs: the URLs, whether to open a browser, and `ASPNETCORE_ENVIRONMENT=Development`, which is what switches on seeding and Swagger. Without a profile, the app runs as Production.
- **Images on Cloudinary.** The database stores only a public ID (such as `SlimFitJeans`), and the query adds the base URL, so images are served by a CDN, resized and converted by URL parameters (`f_auto,q_auto` picks the best format and quality), and survive redeployment, unlike files in `wwwroot`. A wrong public ID gives a Cloudinary 404.
- **Swagger** (`AddSwaggerGen`, `UseSwagger`, `UseSwaggerUI`) generates an OpenAPI description of the endpoints and a page to try them. It is development-only.
- **XML documentation and `CS1591`.** `GenerateDocumentationFile` makes the compiler warn about public members without `///` comments. Making API types `internal` removes the warning for them, and the `///` comments document the rest.
 
## 6. Caching and the basket
 
Each store holds the data it suits. The rule: data that is the same for everyone and read far more than it changes can be cached close to the code. Data that belongs to one customer and changes often has one home, Redis.
 
| Data | Where it lives | Why | Lifetime |
| --- | --- | --- | --- |
| Basket | Redis only, `basket:guest:{id}` for guests, `basket:user:{id}` for users | Every server must see the same basket, and Redis has built-in expiry | Guest 7 days, user 30 days, restarted on every write |
| Catalog responses | Output cache, memory by default | The finished JSON is returned before any code runs. The responses are small and cheap to rebuild | 60 seconds, tag `catalog` |
| Product details for baskets | HybridCache: L1 memory, L2 Redis | A few popular products appear in many baskets | L1 1 minute, L2 10 minutes |
| Output cache store, when `Caching:OutputCacheStore` is `Redis` | Redis | Cached responses and tag eviction are shared between servers | 60 seconds |
 
```mermaid
flowchart LR
    C([Client])
    C -- "GET /products" --> OC{"Output cache<br/>60 s"}
    OC -. "store: memory by default,<br/>Redis if configured" .-> OR[("Redis<br/>output cache")]
    OC -- miss --> CE["Catalog endpoint<br/>and service"] --> SQL[(SQL Server)]
    C -- "PUT /baskets/id" --> BS["BasketService"]
    BS -- "each product" --> L1{"HybridCache L1<br/>memory, 1 min"}
    L1 -- miss --> L2[("HybridCache L2<br/>Redis, 10 min")]
    L2 -- miss --> SQL
    BS -- "SET basket:id with expiry" --> R[("Redis<br/>baskets")]
```
 
A cache hit skips the box it points past. The dotted line is the output cache's store: memory unless `Caching:OutputCacheStore` is `Redis`. A basket read never touches a cache layer: it goes to Redis, the single source of truth.
 
**Output caching** stores the finished HTTP response and replays it, so a hit skips the endpoint, the service, the database and the serializer. It is part of ASP.NET Core.
 
- **The `Catalog` policy:** 60 seconds, `SetVaryByQuery` with every parameter that changes the response (`pageNumber`, `pageSize`, `brandId`, `typeId`, `search`, `minPrice`, `maxPrice`, `sort`) and the tag `catalog`. By default the key contains the whole query string, so `?x=1`, `?x=2`, ... would create an entry per request and fill memory. Listing only the parameters the endpoint reads closes that door, and listing all of them keeps a filtered page from being answered with another page's cache entry. Requests with `search` skip the cache, because free text produces too many distinct keys.
- **Opt in per group,** with `CacheOutput("Catalog")` on the products group (one call covers every product route, including ones added later), never with a global base policy. A global policy would also cache `GET /baskets/{id}` and replay one customer's basket to everyone.
- **Default rules stay on:** only `GET` and `HEAD`, only `200`, nothing for authenticated requests or responses that set cookies. So 400 and 404 replies are never cached.
- **Locking is on by default,** so when an entry expires and many requests arrive, one builds the response and the others wait for it.
- **The tag** lets a future write endpoint call `IOutputCacheStore.EvictByTagAsync` and drop every catalog response at once.
- **Trade-off:** `meta.traceId` is part of the body, so a cached 200 repeats the trace ID of the request that filled the cache. Errors are never cached, so nobody needs a trace ID from a cached reply.
- **Limit:** random product IDs give uncached 404s, so each one still queries SQL.
- **The store is memory by default.** Setting `Caching:OutputCacheStore` to `Redis` registers `AddStackExchangeRedisOutputCache` (package `Microsoft.AspNetCore.OutputCaching.StackExchangeRedis`, its own connection, `InstanceName = "ecommerce-output:"`). Use it only with two or more servers: it makes eviction and cached responses shared, but adds a network round trip to every hit.
 
**HybridCache** combines a memory cache (L1) with Redis as the second level (L2), serializes values, and protects against stampedes: when many callers miss on one key together, one runs the factory and the rest wait for its result. That protection is per server, so three servers can cause up to three queries for a cold key.
 
- **`CachedProductLookup`** calls `GetOrCreateAsync` with the key `product:{id:N}`, built from a `Guid` and never from raw request text. It uses the stateful overload with a `static` lambda, so nothing is allocated on a hit.
- **L1 is shorter than L2.** The L1 lifetime is the longest another server can keep an old value after Redis changed. L2 is long because even a Redis hit saves a SQL query. A restarted or second server fills its memory from Redis and skips SQL.
- **Missing products are not kept.** If the lookup returns `null`, the entry is removed, so a product created later is found at once.
- **Tags:** entries carry `catalog`. `RemoveByTagAsync` marks every older entry as expired. It is logical, so old values stay in memory and Redis until they expire but are never served.
- **The basket price can be stale:** up to 10 minutes old when copied from the cache, then it stays in the basket for days. That is fine to display. An order must use the current price from the database.
- **Not on `ProductService`,** because the output cache already covers those endpoints, and caching them twice would use memory twice for the same data.
 
**Memory or Redis, how I decide.** Memory is fastest: a dictionary read inside the process. A Redis call is a network round trip plus serialization, and an indexed SQL query through EF Core costs more than both. So memory comes first whenever being one server out of date for a minute is acceptable, and Redis is used where servers must agree (the basket) or where a cold server should not hit the database (HybridCache L2). The actual numbers on my machine are worth measuring: `redis-cli --latency` and the SQL log show them.
 
**Open question.** What HybridCache and the product routes do while Redis is stopped has not been checked yet. The basket routes fail with a 500 through the global handler.
 
## 7. Identity and JWT
 
Accounts are a module of their own: a separate `AppIdentityDbContext` in the same database (schema `identity`), `AuthService` for the rules, and a signed token instead of a server-side session.
 
```mermaid
sequenceDiagram
    participant C as Client
    participant A as AuthEndpoints
    participant S as AuthService
    participant I as IdentityService
    participant T as JwtTokenGenerator
    C->>A: POST auth/login with email and password
    A->>A: ValidationEndpointFilter checks the shape
    A->>S: LoginAsync
    S->>I: FindByEmail, then CheckPassword with lockout
    I-->>S: UserAccount and PasswordCheck
    S->>T: Create token for the user
    T-->>S: signed JWT and expiry
    S-->>A: Result with AuthResponse
    A-->>C: 200 with the token
    C->>A: GET auth/me with Authorization Bearer token
    A->>A: JWT middleware checks signature, issuer, audience, expiry
    A->>S: GetCurrentUserAsync with the id from the sub claim
    S-->>C: 200 with the profile
```
 
**Why a token and not a session.** A cookie session makes the server remember each logged-in user, which is harder to scale across servers and awkward for mobile apps and other services. A JWT is self-contained: the server signs a small JSON document once and later only checks the signature, with no lookup. The price is that a token cannot be revoked before it expires, so it lives for 60 minutes.
 
**What is in the token.** Three Base64Url parts, `header.payload.signature`. The payload holds `sub` (the user id), `email`, `name`, `role` (one per role), `jti` (a unique id), `iss`, `aud`, `iat`, `nbf` and `exp`. A JWT is signed, not encrypted, so anyone can read it and nobody can change it; it never holds a password or hash. The algorithm is HS256, a shared secret key, because the same API signs and validates. Asymmetric keys (RS256) matter when other services must validate tokens without being able to create them.
 
**The key.** `Jwt:Key` is at least 32 characters and never in the repository: user secrets in development, `Jwt__Key` in production. Changing it logs everyone out, which is also the emergency way to invalidate every token.
 
**Login safety.** Wrong email and wrong password return the same 401. Five wrong passwords lock the account for five minutes (`UserManager` counts the failures). Passwords are hashed by Identity, never stored.
 
**Testing by hand.** `Auth.http` registers, logs in, captures the token and calls every route, including the 400, 401, 404 and 409 cases.
 
**Left out on purpose:** rate limiting on login and register, refresh tokens, email confirmation and password reset, and CORS for a browser front end. `email-exists` is implemented because the course lists it, but it reveals which emails have accounts, so it should be rate limited or removed before a real launch.
 
## 8. Orders
 
The Order module turns a logged-in user's basket into an order stored in SQL Server. It was designed from the course slides (Sessions 06 and 07), with the changes listed below.
 
### Endpoints
 
| Route | Access | What it does |
| --- | --- | --- |
| `GET /api/v1/delivery-methods` | public, output cached (`Catalog`) | the 4 shipping options, cheapest first |
| `POST /api/v1/orders` | login, header `Idempotency-Key` | basket to order, returns 200 with the order |
| `GET /api/v1/orders` | login | my orders, paged (max 10), newest first, as summaries |
| `GET /api/v1/orders/{id}` | login | one of my orders in full; another user's id gives 404 |
 
The `orders` group uses `RequireAuthorization()` and `NoStore()`. The delivery methods are public data, so they use the `Catalog` cache policy.
 
### The model
 
- **`Order`** (aggregate root): `UserId`, `IdempotencyKey`, `Status`, `ShippingAddress` (an owned `OrderAddress`), `DeliveryMethodId`, `DeliveryMethodName`, `DeliveryCost`, `SubTotal`, `PaymentIntentId`, and the `Items`. `Total` is calculated (`SubTotal + DeliveryCost`), not stored. The order date is `CreatedAt`.
- **`OrderItem`**: `ProductId`, `ProductName`, `PictureUrl`, `UnitPrice`, `Quantity`. `ProductId` is a plain column, not a foreign key.
- **`DeliveryMethod`**: reference data seeded from `delivery.json`; `ShortName` is unique among active rows.
- **`OrderStatus`**: `Pending`, `PaymentReceived`, `PaymentFailed`, `Cancelled`, `Refunded`, stored as text and sent as text.
- **`PaymentIntentId`** and **`RefundId`** are nullable provider ids, each with a unique filtered index (`IS NOT NULL`), so a webhook can find its order and no two orders share a payment or a refund.
- **`RowVersion`** (`IsRowVersion`) is SQL Server's change counter for the row. EF adds it to every `UPDATE ... WHERE`, so if two requests change the same order, the second one affects no row and EF throws `DbUpdateConcurrencyException`. `UnitOfWork` turns that into `ConcurrencyConflictException`, and the services answer `Payment.Busy` (409), so a retry reads the new state. It is optimistic concurrency: no locks are held.
 
### Why it differs from the slides
 
- **The basket comes from the token.** The client sends no `BasketId`; the order is built from `basket:user:{id}`, so nobody can order another person's basket.
- **Snapshots.** The address, the item names, pictures and prices, and the delivery name and cost are copied into the order. Later catalog or address changes never alter an old order. This is why `OrderItem` is flat instead of owning a `ProductItemOrdered`.
- **`UserId`, not the email.** An id never changes, and it needs no lookup. There is no foreign key to the user because accounts live in the identity context.
- **Prices are re-checked from the database in one query** (`ProductsByIdsSpecification`), not through the cached lookup that baskets use. A changed price or a missing product returns `409 Order.BasketOutdated` with the product names, and the order lines are built from catalog values, never from the basket.
- **Idempotency key.** `POST /orders` requires a new Guid in the `Idempotency-Key` header per checkout. The service first looks for an order with that key and returns it. The unique index on (`UserId`, `IdempotencyKey`) is the final guarantee: when two identical requests race, the loser gets `UniqueConstraintViolationException` (translated from SQL Server errors 2601 and 2627 in `UnitOfWork`) and returns the winner's order.
- **Address.** The user's default address, or an `addressId` from the user's own addresses, read through `IIdentityService`.
- **Basket cleanup.** The basket is deleted after the order is saved. If that fails, a retry with the same key returns the order.
 
### The checkout, step by step
 
1. Validate the key and the delivery id (400). 2. Same key already used: return that order. 3. Read the user's basket (400 if empty). 4. Resolve the address (400). 5. Load the delivery method (400). 6. Load the real products in one query and compare prices (409). 7. Build the `Order` with `Order.Create` and save. 8. Delete the basket and return the order.
 
### Status rules
 
The order owns its status rules (section 9 uses them). Each method returns `false` when it changes nothing, so a repeated event is harmless:
 
| Method | Allowed from | Notes |
| --- | --- | --- |
| `AttachPaymentIntent(id)` | `Pending`, `PaymentFailed` | Throws once the order is paid, cancelled or refunded |
| `MarkPaymentReceived()` | `Pending`, `PaymentFailed`, `Cancelled` | `false` if already `PaymentReceived` or `Refunded`. From `Cancelled` on purpose: the customer paid, so the money is real and the order must show it |
| `MarkPaymentFailed()` | `Pending` | A paid order never goes back to failed |
| `Cancel()` | `Pending`, `PaymentFailed` | `false` if already `Cancelled`; throws for a paid or refunded order |
| `MarkRefunded(refundId)` | `PaymentReceived` | `false` if already `Refunded`; throws otherwise |
 
```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> PaymentReceived: payment succeeded
    Pending --> PaymentFailed: payment failed
    PaymentFailed --> PaymentReceived: retry succeeded
    Pending --> Cancelled: expired or cancelled
    PaymentFailed --> Cancelled
    Cancelled --> PaymentReceived: paid after cancellation
    PaymentReceived --> Refunded: admin refund
    Refunded --> [*]
```
 
**Testing by hand.** `Orders.http` runs top to bottom: setup, the errors in the order the service checks them (key, delivery id, empty basket, address, delivery method), the happy path with a fresh `Idempotency-Key`, a repeat with the same key, and the reads. It needs a default address from `Auth.http`.
 
### Known limits
 
Prices in a basket can be up to about 11 minutes old (the product cache), so a customer may see `Order.BasketOutdated` after a price change until the basket is saved again; product update endpoints, when added, should evict the cache. Stock is not tracked. There is no customer endpoint to cancel an order yet: `Cancel()` is used by the expiry worker (section 9).
 
## 9. Payments and refunds
 
The Payment module takes money for an order through Stripe, learns the result from a webhook, expires orders nobody paid, and refunds paid orders on an admin's request. The provider hides behind `IPaymentGateway` (section 2), so only `StripeGateway` knows Stripe.
 
### Endpoints
 
| Route | Access | What it does |
| --- | --- | --- |
| `POST /api/v1/payments/{orderId}` | login, the order's owner | Creates the payment intent for the order, or returns the existing one. Returns `orderId`, `clientSecret`, `amount`, `currency` |
| `POST /api/v1/payments/webhook` | anonymous, signed by Stripe | Receives Stripe's events and updates the order |
| `POST /api/v1/payments/{orderId}/refund` | `Admin` or `SuperAdmin` | Refunds a paid order in full |
 
### How a payment flows
 
```mermaid
sequenceDiagram
    participant C as Client
    participant A as PaymentEndpoints
    participant P as PaymentService
    participant S as Stripe
    C->>A: POST payments/{orderId} with token
    A->>P: CreateOrGetIntentAsync
    P->>S: create intent (key order-{id})
    S-->>P: intent id and client secret
    P-->>C: clientSecret
    C->>S: confirm the payment with the card (Stripe.js)
    S->>A: POST payments/webhook (signed event)
    A->>P: HandleWebhookAsync
    P->>P: order.MarkPaymentReceived, save
    A-->>S: 200
```
 
- **The payment is created from the order, not the basket.** The amount is `order.Total`, computed on the server and converted to the smallest currency unit, so a client can never choose what it pays.
- **The client secret is not stored.** A repeated call asks Stripe for the intent again, so no secret sits in the database. The intent is created once per order: the Stripe idempotency key `order-{id:N}` makes a double click return the same intent.
- **The webhook, not the browser, says "paid".** A browser can close before it reports back, or lie. `ReadWebhook` checks the `Stripe-Signature` header against `Stripe:WebhookSecret` (`EventUtility.ConstructEvent`, with `throwOnApiVersionMismatch: false` so a newer Stripe API version does not reject valid events). A bad signature is a 400. The endpoint reads the raw body, because the signature covers the exact bytes.
- **Webhooks are repeated and arrive late, so handling is idempotent.** The service finds the order by `PaymentIntentId` and returns a `WebhookOutcome`: `Applied`, `Unchanged` (a repeat), `Ignored` (an event or intent we do not track) or `PaidAfterCancellation`. All of them answer 200, because a non-200 makes Stripe retry for days. `PaidAfterCancellation` is logged at the API edge: the customer paid for an order the expiry worker had cancelled, so someone must look at it, and the order shows `PaymentReceived` (section 8).
- **Errors** in `PaymentErrors`: `AlreadyPaid`, `OrderCancelled`, `IntentUnavailable` (Stripe is down or refused), `Busy` (a concurrent change, 409, retry), `InvalidWebhook`, `Rejected`, `NotRefundable`, `RefundFailed`. When Stripe refuses a request, its reason is passed on inside `Payment.Rejected` (a 400); no other Stripe detail reaches the client.
 
### Expiring unpaid orders
 
`UnpaidOrderExpiryWorker` is a `BackgroundService` with a `PeriodicTimer`. Every `Payments:ExpiryCheckIntervalMinutes` (5) it asks `PaymentExpiryService` for orders still `Pending` or `PaymentFailed` for longer than `Payments:PendingOrderTimeoutMinutes` (60). For each order it opens a new scope (the worker is a singleton and `DbContext` is scoped), cancels the Stripe intent first, then calls `order.Cancel()` and saves. If Stripe says the intent already succeeded, the order is not cancelled: the webhook will mark it paid. A failure on one order is logged and the loop goes on with the next. The service lives in Application, which has no logger, so the worker (in API) does the logging.
 
### Refunds
 
An admin refunds a paid order with `POST /payments/{orderId}/refund`. The route requires `Admin` or `SuperAdmin` (read from the token's `role` claims, so a role change applies at the next login).
 
1. The order is loaded with `OrderForRefundSpecification`, which is not scoped to a user. A missing id is a 404.
2. Already `Refunded`: return the stored refund with status `AlreadyRefunded` and call nothing. A repeated request is a success.
3. Not `PaymentReceived` (never paid, failed, cancelled): 409 `Payment.NotRefundable`.
4. `IPaymentGateway.RefundAsync` creates a full refund with the idempotency key `refund-{id:N}`. A Stripe `failed` or `canceled` refund is `Payment.RefundFailed`; a request Stripe refuses (for example `charge_already_refunded`) is `Payment.Rejected`; `pending` counts as success, because the money is already on its way.
5. Only then `order.MarkRefunded(refundId)` and save. Stripe goes first so the worst outcome is "refunded at Stripe, not yet saved"; the admin retries and Stripe returns the same refund. The reverse order could mark an order refunded without moving any money. A concurrent change is `Payment.Busy`.
 
`Order.RefundId` is unique when set, and `MarkRefunded` works only from `PaymentReceived`. The methods that could undo it (`MarkPaymentReceived`, `AttachPaymentIntent`, `Cancel`) all refuse a refunded order, so Stripe repeating an old `payment_intent.succeeded` event cannot turn `Refunded` back into `PaymentReceived`.
 
### Settings
 
| Key | Where | Meaning |
| --- | --- | --- |
| `Stripe:SecretKey`, `Stripe:WebhookSecret` | user secrets, or `Stripe__SecretKey` in production | Both required; the app stops at startup without them. `StripeSettings` is a class, not a record, so `ToString` cannot leak them |
| `Payments:Currency` | `appsettings.json` | `usd` |
| `Payments:PendingOrderTimeoutMinutes` | `appsettings.json` | 60. `appsettings.Development.json` lowers it to 10 so a manual test is not cancelled under your hands; set it to 1 only to test the expiry worker |
| `Payments:ExpiryCheckIntervalMinutes` | `appsettings.json` | 5 |
 
**Testing by hand.** `Payments.http` has the requests (it logs in as the customer and as the seeded superAdmin). With `stripe listen` running, confirm the intent with `stripe payment_intents confirm pi_... --payment-method pm_card_visa`, watch the order become `PaymentReceived`, then refund it as the superAdmin. Test the error cases too: no token (401), a customer token on the refund route (403), an unknown order (404), an unpaid order (409), and the same refund twice (200, `AlreadyRefunded`).
 
### Known limits
 
- Full refunds only. A partial refund needs an amount and a list of refunds on the order.
- Refunds made in the Stripe dashboard, and refunds that fail later, are not noticed: the order stays `PaymentReceived`. Handling `charge.refunded` and `refund.failed` webhooks would fix both.
- Stripe keeps idempotency keys for 24 hours, so a refund retried after that can fail with `Payment.Rejected` and needs a manual fix.
- Only one currency, one payment method type (cards) and one attempt at a time per order. There is no stock reservation, so a paid order can still be for an item that has since sold out.
- The expiry worker runs inside every API instance. With several instances, two may try the same order; the row version makes one of them lose with `Busy`, which is harmless, but a distributed lock or a single worker host would be cleaner.
 
## 10. Every pattern in one table
 
I use this as a revision sheet: for each idea, the problem it removes and where it lives in the code.
 
| Pattern or idea | Problem it solves | Where it lives |
| --- | --- | --- |
| Clean / Onion architecture | Business rules tangled with database and web code | Four projects and their references |
| Dependency inversion | Inner layers needing outer details | Interfaces in Domain, implementations in Infrastructure |
| Dependency injection | Classes creating and hard-wiring their own collaborators | Constructors, `AddApplication`, `AddInfrastructure` |
| Composition root | Wiring scattered across the code | `Program.cs` |
| Rich domain model | Entities that can hold invalid data | Private setters, `Create`, `ChangePrice`, `Rename` |
| Factory method | Objects built without validation | `Product.Create(...)` |
| Repository | Queries spread through business code | `IGenericRepository`, `GenericRepository` |
| Specification | A generic repository cannot say what to filter, include, order, page or select | `ISpecification`, `BaseSpecification`, `SpecificationEvaluator` |
| Fluent include builder | `ThenInclude` used without an include, or EF Core leaking into Application | `IIncludeBuilder`, `IncludeBuilderExtensions` |
| Projection | Loading whole entities to read two names | `Selector`, `ProductProjections` |
| Offset paging with total count | Unbounded lists and heavy responses | `Skip`/`Take`, `CountAsync`, `PagedResult`, `PaginationMeta` |
| Deterministic ordering | Pages that repeat or skip rows | Id tie-breaker in `SpecificationEvaluator` |
| Unit of Work | Partial saves across several repositories | `IUnitOfWork`, `UnitOfWork` |
| Soft delete | Lost history and broken foreign keys | `IsDeleted`, `MarkAsDeleted`, query filter, interceptor |
| Interceptor | Audit dates forgotten or set inconsistently | `AuditableEntityInterceptor` |
| Fluent API configuration | EF Core attributes polluting the Domain | `IEntityTypeConfiguration` classes |
| Migrations | Schema changes without dropping data | `Data/Migrations` |
| Data seeding | An empty database in development | `DataSeeder`, JSON files |
| DTO | Exposing entities and tying clients to the database | `ProductDto`, `ProductBrandDto`, `ProductTypeDto` |
| Result pattern (union) | Exceptions for expected failures, hidden in signatures | `Result<T>`, `Error`, `ProductErrors` |
| Input validation as Result | Bad input turning into a 500 or being silently changed | `PagingErrors` |
| Service layer (use cases) | Business flow living in controllers | `ProductService` |
| Minimal API with endpoint classes | Heavy controllers and a growing `Program.cs` | `IEndpoint`, `ProductEndpoints` |
| API versioning | Breaking existing clients when the contract changes | `AddApiVersioning`, route group |
| Unified response envelope | Clients parsing a different shape per outcome | `ApiResponse` union, `ApiResult` |
| Error envelope for empty 4xx | Bare 404 and 405 responses with no body | `UseStatusCodePages` in `Program.cs` |
| Global exception handling | Stack traces leaking and inconsistent 500s | `GlobalExceptionHandler` |
| Secrets and configuration | Passwords and keys committed to Git | User secrets, `appsettings.json` |
| CDN for images | Images lost on redeploy, no resizing | Cloudinary public IDs and base URL |
| Key-value store with expiry | Temporary data kept in SQL, slow and never cleaned up | Redis, `RedisBasketRepository` |
| Singleton connection multiplexer | A Redis connection opened per request | `AddRedis` |
| Document storage | Table joins for data read as a whole | `CustomerBasket` stored as JSON |
| Output caching | Rebuilding the same catalog response for every request | `AddOutputCache`, `CacheOutput("Catalog")` |
| Two-level cache with stampede protection | Many requests querying SQL for one cold key | `HybridCache`, `CachedProductLookup` |
| Cache invalidation by tag | Stale entries after a catalog change | `CacheTags.Catalog` |
| Server-side pricing | Clients choosing their own price | `BasketService` reads the catalog |
| Central build configuration | Settings and package versions repeated in every project | `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig` |
| Parameter object | A long list of query parameters in every signature | `ProductQuery` with `[AsParameters]` |
| Whitelisted sorting | Client-chosen column names, numeric enum values | `ProductSortOptions` maps text to `ProductSort` |
| Vary by every parameter | A cached page served for the wrong filter | `SetVaryByQuery(...)` in the `Catalog` policy |
| Separate DbContext per module | Accounts and catalog migrating and failing together | `AppIdentityDbContext`, schema `identity`, own history table |
| Ports and adapters for a library | Application depending on `UserManager` | `IIdentityService`, `IdentityService` |
| JWT bearer authentication | Server-side sessions that do not scale or suit mobile clients | `JwtTokenGenerator`, `AddJwtAuthentication` |
| Fail fast on configuration | A missing signing key found on the first login | `JwtSettings.FromConfiguration` |
| Account lockout | Unlimited password guessing | `IdentityService.CheckPasswordAsync`, lockout options |
| Same error for unknown email and wrong password | Listing which emails have accounts | `AuthErrors.InvalidCredentials` |
| Authorization on a route group | A forgotten attribute leaving a route open | `RequireAuthorization()` on the `secured` sub-group |
| Endpoint filter | The same check repeated in every handler | `ValidationEndpointFilter`, `NoStoreEndpointFilter` |
| No-store for personal responses | Tokens and addresses kept in browser or proxy caches | `.NoStore()` on the auth and basket groups |
| Reference data in a migration | Roles missing outside Development | `RoleConfiguration` with `HasData` |
| Unique index as the last guard | Two identical addresses for one user when two requests race | `IX_UserAddresses_UserId_NormalizedKey`, with a friendly check in `AuthService` first |
| Separate key spaces | A guest opening a user's basket by sending the user's id | `GuestBasketKey` and `UserBasketKey` (union cases) |
| Atomic multi-key change | A guest basket merged twice, or half-moved | Redis transaction with `KeyExists` in `MergeAsync` |
| Filtered unique index | Two default addresses for one user, from a bug or a race | `HasIndex(UserId).IsUnique().HasFilter("[IsDefault] = 1")`, plus clear-then-set in one transaction |
| Claims-based roles | A database lookup for roles on every request | `role` claims in the JWT, `RequireRole` |
| Conventional commits | History nobody can read | `feat:`, `fix:`, `refactor:` messages |
| Idempotency key | A double click or a retry creating two orders | `Idempotency-Key` header, unique index on (`UserId`, `IdempotencyKey`), replay in `OrderService` |
| Snapshot at purchase time | Old orders changing when prices, names or addresses change | `OrderItem`, `OrderAddress`, `DeliveryCost` copied into the order |
| Owned value object | An address with no identity needing its own table | `OwnsOne(ShippingAddress)` in `OrderConfiguration` |
| Owner-scoped query | One user reading another user's order | `OrderByIdSpecification(userId, orderId)`, 404 for a foreign id |
| Translating infrastructure errors | The service depending on SQL Server error numbers | `UniqueConstraintViolationException` in `UnitOfWork` |
| Idempotent state transitions | Duplicate or late payment events corrupting the status | `MarkPaymentReceived`, `MarkPaymentFailed`, `Cancel`, `MarkRefunded` on `Order` |
| Optimistic concurrency | Two requests changing one order and the later one silently winning | `RowVersion`, `ConcurrencyConflictException`, `Payment.Busy` |
| Payment provider behind a port | Domain and services depending on the Stripe SDK | `IPaymentGateway`, `StripeGateway` |
| Webhook as the source of truth | Trusting the browser to say a payment succeeded | `POST /payments/webhook`, signature check in `ReadWebhook` |
| Provider idempotency key | A retry charging or refunding twice | `order-{id}` for intents, `refund-{id}` for refunds |
| Background worker with a scope per job | A singleton using a scoped `DbContext`; unpaid orders stuck forever | `UnpaidOrderExpiryWorker`, `PeriodicTimer` |
| Call the provider first, then save | An order marked refunded while no money moved | `PaymentService.RefundAsync` |
| Role-based authorization | Any logged-in user reaching an admin action | `RequireRole(Roles.Admin, Roles.SuperAdmin)` on the refund route |
 
**Considered but not applied:** CQRS and MediatR (separate read and write paths, a dispatcher), a query service for reads that cross several aggregates, write endpoints for the catalog (create, update, delete), partial refunds and refund webhooks (`charge.refunded`, `refund.failed`), a customer cancel endpoint, a Redis hash per basket item, a version check for concurrent basket writes, Redis health checks and a 503 for an unavailable Redis, full-text search (the current search is `LIKE '%text%'`, which cannot use an index), sorting by arbitrary columns, refresh tokens, rate limiting, and a validation library such as FluentValidation (the request bodies use DataAnnotations through an endpoint filter). Automated tests are also next: the `tests/` folder is waiting. They are the natural next topics once this base is clear.