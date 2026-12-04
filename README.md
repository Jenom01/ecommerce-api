# E-Commerce API

Dec 4, 2026 · @Ahmed Mostafa Matar

## 1. The big picture

My solution is four projects arranged so that code references point inward, toward the business model. Almost every choice below follows from that one rule.

&#91;embedded content: request flow · 4 layers\]

The reply travels back the same way: entities become DTOs in Application, the `Result` becomes JSON in the API.

**Why layers at all.** Without them, business rules end up mixed with SQL and HTTP code. Changing the database or web framework then means rewriting logic, and nothing can be tested without a running database. Layers keep the rules in one place that doesn't know how it is stored or delivered.

**The dependency rule.** Inner projects never reference outer ones. This is Clean Architecture, Onion Architecture and Hexagonal Architecture: three names for the same idea. It is enforced by the compiler through `ProjectReference` entries, so breaking it fails the build.

| Project | References | Why |
| --- | --- | --- |
| `Domain` | Nothing | The center must compile alone |
| `Application` | Domain | Use cases use entities and contracts |
| `Infrastructure` | Domain, Application | It implements their interfaces |
| `API` | Application, Infrastructure | Infrastructure only so `Program.cs` can register implementations |

**Dependency inversion.** The inner layer declares an interface (`IUnitOfWork`), and the outer layer implements it (`UnitOfWork`). At runtime the call goes outward, to the database. In source code the reference goes inward. This is the "D" in SOLID, and it is what makes the rule possible.

**Dependency injection (DI) and the composition root.** A class asks for what it needs in its constructor (for example `ProductService(IUnitOfWork unitOfWork, IMapper mapper)`), and the DI container creates and passes those objects. No class calls `new` on its own collaborators. Each layer registers its own services in one extension method (`AddApplication`, `AddInfrastructure`), and `Program.cs` is the composition root: the single place that knows every implementation.

| Lifetime | New instance | Used for |
| --- | --- | --- |
| Singleton | Once for the whole app | `TimeProvider`, the mapping configuration |
| Scoped | Once per HTTP request | `StoreDbContext`, `UnitOfWork`, `ProductService`, the interceptor |
| Transient | Every time requested | Endpoint classes, which hold no state |

A longer-lived service must never depend on a shorter-lived one (a singleton holding a scoped `DbContext` would reuse one context across requests and break).

**SOLID in this project.**

- **Single responsibility:** one class per job (a seeder seeds, an interceptor stamps dates, a handler writes errors).
- **Open/closed:** a new endpoint or entity configuration is a new class, found automatically, with no edits to existing ones.
- **Liskov and interface segregation:** small interfaces (`IEndpoint` has one method) that any implementation can honor.
- **Dependency inversion:** described above.

**Project-level settings.** `net11.0` is required for C# 15 union types. `Nullable` enabled makes the compiler track possible nulls, which is why you see `= default!` ("I promise this is set before use", used for properties EF Core fills in). `ImplicitUsings` adds common `using` lines automatically, so we never write `using System;`. The `.slnx` file is the newer, simpler solution format. Most classes are `internal` so other projects can only reach them through the interfaces.

## 2. Domain layer

The Domain holds the business model and the contracts the outside world must fulfill. It has no packages and no references, so nothing in it knows about SQL, HTTP or any framework.

### Base types

**`BaseEntity<TKey>`** is the parent of every entity. It gives each one an `Id`, `CreatedAt`, `UpdatedAt` and `IsDeleted`, so that code (the repository, the interceptor) can treat all entities alike. The key type is a generic parameter, so a future entity can use `int` or `Guid`. Setters are `protected` or `private`: outside code cannot assign an ID or a date, only the entity itself and EF Core (which sets values through reflection) can.

**`IAuditableEntity`** is a small interface with the same audit members. It exists because `BaseEntity<Guid>` and `BaseEntity<int>` are unrelated types to the compiler, so the interceptor could not say "all entities" with the generic class. One non-generic interface solves that, and it also separates two ideas: having an identity versus having changes tracked.

**`Guid` keys.** A GUID is created without asking the database, cannot be guessed (an integer ID reveals how many rows exist and invites `/products/1`, `/products/2`), and stays unique across systems. The cost is 16 bytes instead of 4. I let EF Core generate them: on SQL Server it produces sequential GUIDs, which keep the index compact, unlike random `Guid.NewGuid()` values.

**Soft delete.** `IsDeleted` plus `MarkAsDeleted()` mark a row as removed instead of erasing it. The problems it solves: history is kept, foreign keys never dangle, and a mistaken delete can be undone. `MarkAsDeleted()` returns early when already deleted, so calling it twice is harmless. The query filter (Infrastructure section) hides these rows automatically.

### Rich entities: `Product`, `ProductBrand`, `ProductType`

An **anemic** model is a class with public getters and setters, where any code can put it in an invalid state (negative price, empty name). A **rich** model protects itself:

- **Private setters:** values change only through methods such as `ChangePrice`, `Rename`, `UpdateDetails`.
- **Private constructors plus a `Create` factory:** the only way to build an object is through validation, so an invalid `Product` cannot exist. A second parameterless private constructor exists purely so EF Core can materialize rows.
- **Validation inside the entity:** `ArgumentException.ThrowIfNullOrWhiteSpace`, length checks and `price <= 0` checks throw exceptions. These guard against programming mistakes, since user input should be validated before it reaches the entity.
- **`Trim()`** normalizes input so `" Nike "` and `"Nike"` are the same value.
- **Constants** such as `MaxNameLength` are used twice: by the validation and by the database configuration, so the limit is defined once.
- **`BrandId` plus `Brand`:** the ID is the foreign key stored in the column, the navigation property lets code read the related object.
- **`private readonly List<Product> _products` exposed as `IReadOnlyCollection`:** callers can read a brand's products but cannot add to the list behind the entity's back. EF Core fills the private field by convention.
- **`decimal` for `Price`:** `double` cannot represent money exactly.

### Contracts (interfaces)

**`IGenericRepository<TEntity, TKey>`** is the **Repository pattern**: an interface that looks like an in-memory collection (`GetByIdAsync`, `GetAllAsync`, `Add`, `Update`, `Delete`) so business code never writes queries. It is generic so the operations are written once for every entity. The constraint `where TEntity : BaseEntity<TKey>` limits it to real entities. `Add`, `Update` and `Delete` are synchronous because they only record intent; nothing reaches the database yet. Methods take a `CancellationToken` so the database query stops if the client disconnects, and return `Task<TEntity?>` where `?` says "may be null".

**`ISpecification<TEntity, TKey>`** is the **Specification pattern**: a query described as an object. It carries `Criteria` (the filter) and `Includes` (related data to load). It solves two problems: a generic repository cannot know which related data each query needs (without it, `Brand` and `Type` came back `null`), and exposing EF Core's `Include` would drag EF into the Domain. The filter is an `Expression<Func<...>>`, not a `Func<...>`: an expression is data that EF can translate to SQL, while a plain function would force loading every row and filtering in memory.

**`IUnitOfWork`** is the **Unit of Work pattern**: one object that hands out repositories and commits all their changes together with `SaveChangesAsync`. Changes made through several repositories are saved in a single transaction, so either everything is written or nothing is.

In this project the contracts live in Domain, as in our course. Many Clean Architecture projects put them in Application instead. Both respect the dependency rule.

## 3. Infrastructure layer

Infrastructure is where the outside world lives: the database, files, later email and payments. It implements the Domain contracts using EF Core and SQL Server. Most of its classes are `internal`, so the rest of the solution can only reach them through interfaces.

### The database model

**`StoreDbContext`** is EF Core's session with the database. It already behaves like a repository plus a unit of work: each `DbSet<T>` is a table, and `SaveChangesAsync` writes every tracked change in one transaction. The constructor receives `DbContextOptions` (provider and connection string) and passes it to the base class. The `DbSet` properties use `=> Set<T>()` so they are never null. `OnModelCreating` builds the model: it calls `ApplyConfigurationsFromAssembly`, which finds every `IEntityTypeConfiguration<T>` class automatically, so a new entity's configuration is picked up without editing the context.

**Entity configurations (Fluent API).** Mapping rules live here, not as attributes like `[MaxLength]` on entities, which keeps the Domain free of EF Core. What each line does:

- `HasMaxLength(n)`: a bounded `nvarchar(n)` column instead of `nvarchar(max)`. `IsUnicode(false)` makes it `varchar`, which is smaller but cannot store Arabic text.
- `HasPrecision(18, 2)`: a decimal with 18 digits and 2 after the point, so prices are not rounded or truncated silently.
- `HasOne(...).WithMany(...).HasForeignKey(...)`: defines the one-to-many relationship and which property holds the key.
- `OnDelete(DeleteBehavior.Restrict)`: by default, deleting a brand would cascade and delete all its products. Restrict blocks that.
- `HasIndex(...).IsUnique().HasFilter("[IsDeleted] = 0")`: no two active brands share a name, while soft-deleted rows can repeat names.

**The soft-delete query filter.** `ApplySoftDeleteFilters` loops over every root entity type that implements `IAuditableEntity` (`BaseType == null` skips derived types, which inherit the filter) and builds `e => !e.IsDeleted` with expression trees. Expression trees are needed because the code runs once for many types, so a normal lambda with a known type cannot be written. Every query now hides deleted rows automatically, and `IgnoreQueryFilters()` opts out (the seeder uses it).

**The interceptor.** `AuditableEntityInterceptor` hooks into `SaveChanges` and runs just before EF writes. It solves the "someone forgot to set the date" problem by doing it in one place:

- **Added:** sets `CreatedAt`.
- **Modified:** marks `CreatedAt` as not modified (so `Update()` cannot overwrite the original date) and sets `UpdatedAt`.
- **Deleted:** switches the entry to `Modified` and calls `MarkAsDeleted()`, turning every `Remove` into a soft delete.

Both `SavingChanges` and `SavingChangesAsync` are overridden so sync and async saves behave the same. It uses `TimeProvider` instead of `DateTime.UtcNow` so tests can supply a fake clock, and `DateTimeOffset` so the stored value carries its offset. Limit: `ExecuteUpdate` and `ExecuteDelete` bypass the change tracker, so the interceptor never sees them.

**Migrations.** A migration is a C# file describing a schema change (create table, add column). EF compares our model with the last snapshot and generates it. The `Design` package supplies the tooling, and `dotnet ef` (or `Add-Migration` with the `Tools` package) runs it. Migrations beat `EnsureCreated` because they change an existing database without dropping it, and they are versioned in Git. EF records applied ones in the `__EFMigrationsHistory` table, and `MigrateAsync()` applies the missing ones. The migrations live in Infrastructure (where the context is), while the startup project (API) supplies configuration.

### Repository, specifications, unit of work

**`GenericRepository<TEntity, TKey>`** implements the Domain contract on top of `DbSet`. Points worth knowing:

- `FindAsync([id!], ct)` passes the key as an array. Writing `FindAsync(id, ct)` would treat `ct` as a second key value and throw at runtime.
- Read methods use `AsNoTracking()` (suggested in the review step): EF skips change tracking for data that will not be modified, which saves memory and time.
- `ToListAsync` runs the query inside the repository, so no half-built `IQueryable` leaks to other layers.

**`SpecificationEvaluator`** turns a specification into a query: apply `Criteria` with `Where`, then fold each include with `Include`. LINQ queries are **deferred**: building them runs nothing, and SQL is sent only when `ToListAsync` or `FirstOrDefaultAsync` is called.

**`UnitOfWork`** creates repositories on demand and caches them in a `Dictionary<Type, object>` keyed by the entity type, so every call in one request shares the same repository and the same `DbContext`. It is registered as scoped, one instance per request. A plain `Dictionary` is correct here: a scoped object is used by one request at a time, and `DbContext` itself is not thread-safe, so protecting only the dictionary (`ConcurrentDictionary`, or a lock) would add cost without making parallel use safe.

### Seeding

`DataSeeder` loads initial data (6 brands, 4 types, 13 products) so the API has something to return.

- **JSON files** are copied next to the build output by `<None Update="..." CopyToOutputDirectory="PreserveNewest" />`. They are separate files, not embedded in the DLL, and are read through `AppContext.BaseDirectory`.
- **Seed records** (`LookupSeed`, `ProductSeed`) exist because the JSON does not match the entities. Entities have private setters and constructors that the deserializer cannot use, and the JSON refers to brands by position (`BrandId: 2`), not by GUID. Reading into plain records, then calling `Create(...)`, keeps the entity validation in force.
- **Position, then name, then GUID:** position `2` in `brands.json` gives the name `ZARA`, and a dictionary of name to ID from the database gives its real GUID.
- **Order matters:** brands and types first, because products have foreign keys to them. Each step saves before the next, so the next step can query the saved rows.
- **`AnyAsync` guard per table** (with `IgnoreQueryFilters`) makes seeding idempotent: restarting adds nothing, and soft-deleted rows still count as existing.
- **`JsonSerializerOptions` is `static readonly`**: creating it is expensive, and it caches metadata, so one shared instance is faster. `PropertyNameCaseInsensitive` lets `"Name"` match `Name` and `name`.
- **Migration runs before seeding, in development only:** changing the schema and adding data are separate jobs, and production databases should be migrated deliberately during deployment.

### Registration (`AddInfrastructure`)

- `AddSingleton(TimeProvider.System)`: the real clock, replaceable in tests.
- `AddScoped<AuditableEntityInterceptor>()`: scoped so it can later receive the current user.
- `AddDbContext<StoreDbContext>((serviceProvider, options) => ...)`: the overload with `serviceProvider` lets it resolve the interceptor from the container. `UseSqlServer(...)` picks the provider and reads `ConnectionStrings:DefaultConnection`.
- `AddScoped<IUnitOfWork, UnitOfWork>()` and the seeder: an interface mapped to its implementation.

In the connection string, `Server=.\SQLEXPRESS` is the local SQL Express instance, `Trusted_Connection=True` uses our Windows login instead of a password, and `TrustServerCertificate=True` skips certificate validation (acceptable on a development machine only).

## 4. Application layer

Application holds the use cases: what the system does, such as "get a product by ID". It uses Domain entities and contracts, and knows nothing about SQL or HTTP. Files are grouped by feature (`Products/`), with shared pieces in `Common/`, so everything for one feature sits together and a future `Orders/` folder is self-contained.

### The Result pattern with a union

**The problem.** A method such as `GetProductById` can fail in expected ways (product not found). Throwing an exception for that is slow, hides the failure from the method signature, and forces callers to guess what to catch. The Result pattern returns the outcome as a value instead.

**`Error`** is a record with a `Code` (stable and machine-readable, like `Product.NotFound`), a `Description` (readable) and an `ErrorType` (`Failure`, `Validation`, `NotFound`, `Conflict`). The type says *what kind* of problem it is, and the API layer decides what that means in HTTP (404, 400, 409). Application therefore never mentions status codes. A record gives value equality and a short declaration, and `sealed` prevents inheritance.

**`public union Result<T>(T, Error) where T : notnull;`** is a C# 15 union: a value that is exactly one of the listed cases. A method returning `Result<ProductDto>` must give either a `ProductDto` or an `Error`, and the compiler converts either one implicitly, so `return ProductErrors.NotFound;` and `return dto;` both compile. A `switch` over the union is checked for exhaustiveness: forget a case and you get a warning. `where T : notnull` stops `T` from being a nullable type, which would blur "has a value" with "is null". The non-generic `Result(Ok, Error)` serves operations with no data to return (a future delete), with `Ok` as an empty marker type.

A default-initialized union contains nothing, and a `switch` over it throws. So always return a real value or an `Error`.

**Exceptions versus Result.** Exceptions remain for programmer mistakes and truly unexpected failures (database down), which the API's global handler catches. Result is for outcomes the business expects.

**`ProductErrors`** is a static class of pre-built `Error` values, so the same code and message are never retyped in different places.

### DTOs and mapping

**DTOs** (`ProductDto`, `BrandDto`, `TypeDto`) are the shapes sent to clients. Returning entities directly would expose internal fields (audit columns, `IsDeleted`), tie the public API to the database layout, and risk serialization loops through navigation properties. `ProductDto` flattens brand and type to names, which is what a client displays. The small ones are `record`s, immutable and concise.

**Mapster** copies entity properties to DTO properties. Same-named properties map by convention, and `ProductMappingConfig` (an `IRegister`) states the exceptions: `ProductBrand` from `Brand.Name`, `ProductType` from `Type.Name`, and `PictureUrl` built from a base URL plus the stored path. Details:

- It receives `baseUrl` through its constructor, so one rule works in every environment: only the configuration value changes, not the data in the database.
- The URL builder trims slashes so we never get `//` or a missing `/`.
- A private `TypeAdapterConfig` is created and `Compile()` is called at startup, so a broken mapping fails when the app starts instead of on the first request. A missing `BaseUrl` throws immediately for the same reason.
- `IMapper` is registered so services can call `mapper.Map<TDto>(entity)`.

I replaced AutoMapper because it moved to a commercial license. Mapster is a free alternative with the same job. `ProjectToType` is a variant that builds the mapping into the SQL `SELECT`, loading only the needed columns.

### Services and specifications

**`IProductService` and `ProductService`** are the use cases. The service receives `IUnitOfWork` and `IMapper`, asks the repository for data (passing a specification), maps to DTOs and returns a `Result`. It never touches `DbContext`. It returns `ProductErrors.NotFound` when the repository gives `null`, and it is `internal` with only the interface public. It is registered as scoped because it depends on the scoped unit of work.

**`BaseSpecification<TEntity, TKey>`** implements `ISpecification`: a nullable `Criteria` set through the constructor, a private list of includes exposed read-only, and a protected `AddInclude` for subclasses. **`ProductWithBrandAndTypeSpecification`** has two constructors: one with no filter (all products) and one with `p => p.Id == id`, and both add the brand and type includes. This is what fixed the earlier `null` brand and type problem.

### Registration (`AddApplication`)

It builds the mapping config, registers it as a singleton (it is read-only after `Compile()`), registers `IMapper`, and maps `IProductService` to `ProductService` as scoped. The `Microsoft.Extensions.*.Abstractions` packages give Application the interfaces `IServiceCollection` and `IConfiguration` without pulling in the whole web framework.

**Alternative worth knowing:** a query service in Infrastructure (an interface in Application, SQL in Infrastructure) can serve reads more efficiently than repository plus specification, and it is the first step toward CQRS (separate read and write models). It was discussed but not applied.

## 5. API layer

The API is the web edge and the runnable host. It receives HTTP, calls Application services, and turns results into JSON. It also holds the composition root.

### Minimal APIs and endpoint classes

**Minimal APIs versus controllers.** Controllers are classes with attributes and a base class, and MVC machinery (model binding, filters, views support) runs around them. Minimal APIs map a route straight to a function, which is lighter and faster to start, and the code reads like a route table. I kept structure by grouping routes into classes.

**`IEndpoint`** has one method, `MapEndpoint(IEndpointRouteBuilder app)`. Each feature implements it (`ProductEndpoints`), so adding a feature means adding a class, not editing `Program.cs`.

**`AddEndpoints`** scans the assembly with reflection for non-abstract classes implementing `IEndpoint` and registers each (`TryAddEnumerable` prevents duplicates). **`MapEndpoints`** resolves them all and calls `MapEndpoint`. Endpoints are transient because they hold no state.

**`ProductEndpoints`.** `app.MapGroup("products")` gives all routes a shared prefix, and `WithTags` groups them in Swagger. `MapGet("{id:guid}", ...)` maps a route where `:guid` is a route constraint: a value that is not a GUID does not match, so `/products/brands` can never be read as an ID. The handlers are `static` methods that ask for what they need as parameters: the service (from DI), the `Guid id` (from the route) and a `CancellationToken` (tied to the request, set when the client disconnects). `WithSummary` and `Produces<T>(status)` describe each route for Swagger. They are required because the handlers return `IResult`, which hides the body type.

### Versioning

A public API is a contract: changing a response shape breaks existing clients. Versioning lets `/api/v1/...` keep working while `/api/v2/...` evolves.

- **`AddApiVersioning`** with `UrlSegmentApiVersionReader`: the version is read from the path (`v{version:apiVersion}`).
- **`DefaultApiVersion = 1` and `AssumeDefaultVersionWhenUnspecified`:** a request without a version is treated as v1.
- **`ReportApiVersions`:** responses carry an `api-supported-versions` header, which you can see in Swagger.
- **`NewApiVersionSet().HasApiVersion(1)`** declares the supported versions, and `WithApiVersionSet` attaches it to the route group.
- **`AddApiExplorer` with `GroupNameFormat = "'v'V"` and `SubstituteApiVersionInUrl`:** makes Swagger show `/api/v1/products` instead of a literal `{version}` placeholder.

### Unified responses

Every reply has the same shape, so clients write one parser: `success`, `data` or `error`, an optional `message`, and `meta.traceId`.

**`ApiResponse<T>` is a union of `SuccessResponse<T>` and `ErrorResponse`.** A reply is one or the other, never both, and a `switch` over it is exhaustive. I never serialize the union itself. I unwrap it and write the case record, because JSON union support in .NET is new and cannot tell apart cases that are all objects.

- **`success`** is a read-only property that is always `true` or `false`. `[JsonPropertyOrder(-1)]` puts it first in the JSON.
- **`ErrorResponse.StatusCode`** carries the HTTP status to the writer and is marked `[JsonIgnore]` so it is not part of the body.
- **`ApiError`** holds `Code`, `Description` and optional validation `Details` (one entry per invalid field).
- **`ApiMeta`** holds the `TraceId`, which ties a client's failed request to our server logs, and optional `PaginationMeta`. The pagination class validates its inputs and computes `TotalPages`, `HasNextPage` and `HasPreviousPage` for list endpoints.
- **`ConfigureHttpJsonOptions` with `WhenWritingNull`:** omits null fields, so success replies carry no `error` and failures carry no `data`. Property names are camelCase by default.

**`ApiResult<T>`** implements `IResult`, ASP.NET's interface for "something that can write itself to the response". Its `ExecuteAsync(HttpContext)` gets the trace ID from `Activity.Current` (falling back to `TraceIdentifier`), converts the application `Result<T>` into an `ApiResponse<T>`, maps `ErrorType` to a status code (`Validation` 400, `NotFound` 404, `Conflict` 409, anything else 500), and writes JSON. The extension `ToApiResult()` makes each endpoint a single line. This is the only place where application errors meet HTTP.

### Exception handling

**`GlobalExceptionHandler`** implements `IExceptionHandler`. It catches anything unexpected, logs the full exception with the method and path (structured logging: `{Method}` and `{Path}` become searchable fields), and returns a generic 500 in the same unified shape. The client never sees a stack trace or internal message, which would leak implementation details. `AddExceptionHandler<T>()` registers it, and `UseExceptionHandler()` must be the first middleware so it wraps everything after it. `AddProblemDetails()` stays registered because `UseExceptionHandler()` requires it as a fallback.

### `Program.cs` in order

1. `WebApplication.CreateBuilder(args)` loads configuration (`appsettings.json`, environment-specific file, user secrets in Development, environment variables) and sets up logging and DI.
2. Services are registered: JSON options, versioning, endpoints, Swagger, `AddApplication`, `AddInfrastructure`, problem details, the exception handler.
3. `builder.Build()` freezes the container and creates the app.
4. The **middleware pipeline** is built, and order matters because each request passes through it top to bottom: exception handler first, then (development only) database migration, seeding and Swagger, then `UseHttpsRedirection`, then `MapEndpoints`.
5. `app.Run()` starts the server.

Migration and seeding run only in Development, through `InitializeDatabaseAsync`, which creates a scope (because `DbContext` is scoped and no request exists at startup) and disposes it with `await using`.

### Configuration and images

- **`appsettings.json`** holds non-secret settings: logging levels, the connection string, the image base URL, `AllowedHosts`.
- **User secrets** (`UserSecretsId` in the `.csproj`) store secrets outside the project folder so they are never committed. Production uses environment variables or a secret store.
- **`launchSettings.json`** defines profiles for local runs: the URLs, whether to open a browser, and `ASPNETCORE_ENVIRONMENT=Development`, which is what switches on seeding and Swagger. Without a profile, the app runs as Production.
- **Images on Cloudinary.** The database stores only a public ID (such as `SlimFitJeans`), and the mapping adds the base URL, so images are served by a CDN, resized and converted by URL parameters (`f_auto,q_auto` picks the best format and quality), and survive redeployment, unlike files in `wwwroot`. A wrong public ID gives a Cloudinary 404.
- **Swagger** (`AddSwaggerGen`, `UseSwagger`, `UseSwaggerUI`) generates an OpenAPI description of the endpoints and a page to try them. It is development-only.
- **XML documentation and `CS1591`.** `GenerateDocumentationFile` makes the compiler warn about public members without `///` comments. Making API types `internal` removes the warning for them, and the `///` comments document the rest.

## 6. Every pattern in one table

I use this as a revision sheet: for each idea, the problem it removes and where we can find it in the code.

| Pattern or idea | Problem it solves | Where it lives |
| --- | --- | --- |
| Clean / Onion architecture | Business rules tangled with database and web code | Four projects and their references |
| Dependency inversion | Inner layers needing outer details | Interfaces in Domain, implementations in Infrastructure |
| Dependency injection | Classes creating and hard-wiring their own collaborators | Constructors, `AddApplication`, `AddInfrastructure` |
| Composition root | Wiring scattered across the code | `Program.cs` |
| Rich domain model | Entities that can hold invalid data | Private setters, `Create`, `ChangePrice`, `Rename` |
| Factory method | Objects built without validation | `Product.Create(...)` |
| Repository | Queries spread through business code | `IGenericRepository`, `GenericRepository` |
| Specification | A generic repository cannot say what to filter or include | `ISpecification`, `BaseSpecification`, `SpecificationEvaluator` |
| Unit of Work | Partial saves across several repositories | `IUnitOfWork`, `UnitOfWork` |
| Soft delete | Lost history and broken foreign keys | `IsDeleted`, `MarkAsDeleted`, query filter, interceptor |
| Interceptor | Audit dates forgotten or set inconsistently | `AuditableEntityInterceptor` |
| Fluent API configuration | EF Core attributes polluting the Domain | `IEntityTypeConfiguration` classes |
| Migrations | Schema changes without dropping data | `Data/Migrations` |
| Data seeding | An empty database in development | `DataSeeder`, JSON files |
| DTO | Exposing entities and tying clients to the database | `ProductDto`, `BrandDto`, `TypeDto` |
| Object mapping | Repetitive copying between entities and DTOs | Mapster, `ProductMappingConfig` |
| Result pattern (union) | Exceptions for expected failures, hidden in signatures | `Result<T>`, `Error`, `ProductErrors` |
| Service layer (use cases) | Business flow living in controllers | `ProductService` |
| Minimal API with endpoint classes | Heavy controllers and a growing `Program.cs` | `IEndpoint`, `ProductEndpoints` |
| API versioning | Breaking existing clients when the contract changes | `AddApiVersioning`, route group |
| Unified response envelope | Clients parsing a different shape per outcome | `ApiResponse` union, `ApiResult` |
| Global exception handling | Stack traces leaking and inconsistent 500s | `GlobalExceptionHandler` |
| Secrets and configuration | Passwords and keys committed to Git | User secrets, `appsettings.json` |
| CDN for images | Images lost on redeploy, no resizing | Cloudinary public IDs and base URL |
| Conventional commits | History nobody can read | `feat:`, `fix:`, `refactor:` messages |

**Considered but not applied:** CQRS and MediatR (separate read and write paths, a dispatcher), a query service for reads, pagination, authentication and authorization, and validation on input. They are the natural next topics once this base is clear.
