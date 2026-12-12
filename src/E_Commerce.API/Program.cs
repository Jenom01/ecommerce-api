using Asp.Versioning;
using E_Commerce.API.Endpoints;
using E_Commerce.API.ExceptionHandling;
using E_Commerce.Application;
using E_Commerce.Application.Common.Caching;
using E_Commerce.Infrastructure;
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