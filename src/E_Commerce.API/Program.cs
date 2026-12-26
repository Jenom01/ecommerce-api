using Asp.Versioning;
using E_Commerce.API.Authentication;
using E_Commerce.API.Endpoints;
using E_Commerce.API.ExceptionHandling;
using E_Commerce.API.Responses;
using E_Commerce.API.Workers;
using E_Commerce.Application;
using E_Commerce.Application.Common.Caching;
using E_Commerce.Infrastructure;
using Microsoft.OpenApi;
using System.Diagnostics;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services
    .AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1);
        options.AssumeDefaultVersionWhenUnspecified = true;
        options.ReportApiVersions = true;
        options.ApiVersionReader = new UrlSegmentApiVersionReader();
    })
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'V";
        options.SubstituteApiVersionInUrl = true;
    });

// Endpoints, Swagger and the layers' services.
builder.Services.AddEndpoints();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste the token from /auth/login. Do not type the word Bearer."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

builder.Services.AddApplication(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHostedService<UnpaidOrderExpiryWorker>();

builder.Services.AddJwtAuthentication(builder.Configuration);

// Output cache store: memory by default; Redis when configured, so several servers can share cached responses.
if (string.Equals(builder.Configuration["Caching:OutputCacheStore"], "Redis",
    StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddStackExchangeRedisOutputCache(options =>
    {
        options.Configuration = builder.Configuration.GetConnectionString("Redis");
        options.InstanceName = "ecommerce-output:";
    });
}

builder.Services.AddOutputCache(options =>
{
    // Policy for catalog reads. It varies by every parameter that changes the response (a missing one would return the wrong page),
    // and by nothing else, so random query keys cannot fill the cache. Searches are skipped: free text makes too many distinct keys.
    options.AddPolicy("Catalog", policy => policy
        .With(context => !context.HttpContext.Request.Query.ContainsKey("search"))
        .Expire(TimeSpan.FromSeconds(60))
        .SetVaryByQuery("pageNumber", "pageSize", "brandId", "typeId",
            "search", "minPrice", "maxPrice", "sort")
        .Tag(CacheTags.Catalog));
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

// First in the pipeline, so it wraps everything after it and turns unexpected exceptions into the standard 500.
app.UseExceptionHandler();

// Gives empty 4xx replies (no route, wrong method) the same JSON envelope as every other error.
app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;
    var traceId = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;

    var (code, text) = response.StatusCode switch
    {
        StatusCodes.Status401Unauthorized => ("Auth.Unauthorized", "You must log in to access this resource."),
        StatusCodes.Status403Forbidden => ("Auth.Forbidden", "You do not have permission to access this resource."),
        StatusCodes.Status404NotFound => ("Request.NotFound", "The requested resource was not found."),
        StatusCodes.Status405MethodNotAllowed => ("Request.MethodNotAllowed", "The method is not allowed for this route."),
        _ => ("Request.Failed", "The request could not be completed.")
    };

    var error = new ErrorResponse(new ApiError(code, text), new ApiMeta(traceId), text)
    {
        StatusCode = response.StatusCode
    };

    await response.WriteAsJsonAsync(error);
});

if (app.Environment.IsDevelopment())
{
    await app.Services.InitializeDatabaseAsync();

    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseOutputCache();
app.MapEndpoints();

app.Run();