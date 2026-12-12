using Asp.Versioning;
using E_Commerce.API.Endpoints;
using E_Commerce.API.ExceptionHandling;
using E_Commerce.API.Responses;
using E_Commerce.Application;
using E_Commerce.Application.Common.Caching;
using E_Commerce.Infrastructure;
using System.Diagnostics;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull);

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

builder.Services.AddEndpoints();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddApplication(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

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

app.UseExceptionHandler();

app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;
    var traceId = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;

    var (code, text) = response.StatusCode switch
    {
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
app.UseOutputCache();
app.MapEndpoints();

app.Run();