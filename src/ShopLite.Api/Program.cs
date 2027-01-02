using System.Diagnostics;
using System.Text.Json.Serialization;
using FastEndpoints;
using FastEndpoints.Swagger;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShopLite.Api.Catalog.Data;
using ShopLite.Api.Catalog.Endpoints;
using ShopLite.Api.Catalog.Options;
using ShopLite.Api.Catalog.Services;
using ShopLite.Api.Common;
using ShopLite.Api.Orders.Data;
using ShopLite.Api.Orders.Services;

// =====================================================================================
// ShopLite API: composition root.
// Phase 1 (before Build): register services in the DI container.
// Phase 2 (after Build):  build the middleware pipeline and map endpoints.
// =====================================================================================

var builder = WebApplication.CreateBuilder(args);

// ---------- configuration / options (fail at startup on bad config, not on the first request)
builder.Services.AddOptions<CatalogOptions>()
    .BindConfiguration(CatalogOptions.SectionName)
    .ValidateDataAnnotations()
    .Validate(o => o.DefaultPageSize <= o.MaxPageSize, "Catalog:DefaultPageSize must be <= Catalog:MaxPageSize")
    .ValidateOnStart();

// ---------- infrastructure
// The connection string holds a password, so it comes from user-secrets (dev) or env vars, never appsettings.json:
//   dotnet user-secrets set "ConnectionStrings:ShopLite" "Host=localhost;Port=5433;Database=shoplite;Username=shoplite;Password=<from .env>" --project src/ShopLite.Api
var connectionString = builder.Configuration.GetConnectionString("ShopLite")
    ?? throw new InvalidOperationException(
        "Connection string 'ShopLite' is missing. Set it with dotnet user-secrets (see README).");

// Weeks 1–2: both modules share one database but use separate schemas, DbContexts and
// migration history tables (ADR-001). In Week 3 each moves to its own service and database.
builder.Services.AddDbContext<CatalogDbContext>(options => options
    .UseNpgsql(connectionString, npgsql =>
        npgsql.MigrationsHistoryTable("__ef_migrations_history", CatalogDbContext.Schema))
    .UseSnakeCaseNamingConvention());   // StockQuantity → stock_quantity (no quoting needed in raw SQL)

builder.Services.AddDbContext<OrdersDbContext>(options => options
    .UseNpgsql(connectionString, npgsql =>
        npgsql.MigrationsHistoryTable("__ef_migrations_history", OrdersDbContext.Schema))
    .UseSnakeCaseNamingConvention());

builder.Services.AddSingleton(TimeProvider.System);   // .NET built-in clock (UTC); tests can pass a fake one

// ---------- application services
builder.Services.AddScoped<ICurrentUser, DemoCurrentUser>();   // Week 3: replaced by a JWT-based implementation
builder.Services.AddScoped<StockService>();
builder.Services.AddScoped<ICatalogClient, InProcessCatalogClient>();   // Week 3: HttpCatalogClient
builder.Services.AddSingleton<IOrderNumberGenerator, OrderNumberGenerator>();
builder.Services.AddScoped<OrderService>();

// Registers the FluentValidation validators used by minimal APIs (Catalog), as scoped services.
// FastEndpoints validators (classes deriving from FastEndpoints.Validator<T>) are SKIPPED here:
// FastEndpoints creates and caches those itself as singletons. Registering them as scoped too makes
// FastEndpoints fail with "Cannot resolve scoped service ... from root provider".
builder.Services.AddValidatorsFromAssemblyContaining<Program>(
    filter: scan => !IsFastEndpointsValidator(scan.ValidatorType));

// ---------- web concerns
// Enums are sent as strings ("LowStock") instead of numbers (1) in every JSON response.
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// FastEndpoints (Orders module): finds every Endpoint<,> and Validator<> class in this project.
builder.Services.AddFastEndpoints();

builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = ctx =>
        ctx.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<ShopLiteExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();   // lets the OpenAPI generator see the minimal API (Catalog) endpoints

// OpenAPI document + Swagger UI via FastEndpoints.Swagger (NSwag). Unlike Swashbuckle, it documents
// BOTH FastEndpoints (Orders) and minimal APIs (Catalog). JSON at /swagger/v1/swagger.json (used in Week 2).
builder.Services.SwaggerDocument(options =>
{
    options.DocumentSettings = settings =>
    {
        settings.DocumentName = "v1";
        settings.Title = "ShopLite API";
        settings.Version = "v1";
        settings.SchemaSettings.SchemaProcessors.Add(new RequiredPropertiesSchemaProcessor());
    };
    options.ShortSchemaNames = true;           // "ProductDto" instead of "ShopLite.Api.Catalog.Contracts.ProductDto"
    options.AutoTagPathSegmentIndex = 0;       // use our explicit tags (Products, Categories, Orders)
    options.SerializerSettings = serializer => serializer.Converters.Add(new JsonStringEnumConverter());
});

// /health reports Unhealthy if PostgreSQL can't be reached.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<CatalogDbContext>()
    .AddDbContextCheck<OrdersDbContext>();

var app = builder.Build();

// ---------- database (Development only: apply migrations + seed demo data)
if (app.Environment.IsDevelopment())
{
    await app.InitializeCatalogDatabaseAsync();
    await app.InitializeOrdersDatabaseAsync();
}

// ---------- pipeline (order matters: exception handler first so it wraps everything)
app.UseExceptionHandler();
app.UseStatusCodePages();   // bare 404/405 responses get a ProblemDetails body

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();   // dev runs on plain http:5080 so the Vite proxy (Week 2) can call it
}

// ---------- endpoints
app.MapCatalogEndpoints();   // minimal APIs: /api/products, /api/categories

// FastEndpoints: /api/orders...
app.UseFastEndpoints(config =>
{
    config.Endpoints.RoutePrefix = "api";
    config.Serializer.Options.Converters.Add(new JsonStringEnumConverter());

    // Return validation errors in the SAME shape as the Catalog endpoints (ASP.NET ValidationProblemDetails:
    // { title, status, errors: { "items[0].quantity": ["..."] }, traceId }) so the UI handles one format.
    config.Errors.ProducesMetadataType = typeof(HttpValidationProblemDetails);
    config.Errors.ResponseBuilder = (failures, httpContext, statusCode) =>
    {
        var errors = failures
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());

        var problem = new HttpValidationProblemDetails(errors)
        {
            Title = "One or more validation errors occurred.",
            Status = statusCode
        };
        problem.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        return problem;
    };
});

app.MapHealthChecks("/health");

if (app.Environment.IsDevelopment())
{
    app.UseSwaggerGen();   // Swagger UI at /swagger (after UseFastEndpoints, as FastEndpoints.Swagger requires)
}

await app.RunAsync();

// True if the type derives from FastEndpoints.Validator<T> (FastEndpoints manages those validators itself).
static bool IsFastEndpointsValidator(Type type)
{
    for (var current = type.BaseType; current is not null; current = current.BaseType)
    {
        if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(FastEndpoints.Validator<>))
        {
            return true;
        }
    }

    return false;
}

// Exposed so WebApplicationFactory<Program> can host the app in integration tests (Week 3).
// It must live in the global namespace to match the compiler-generated top-level Program class.
#pragma warning disable CA1050 // Declare types in namespaces
public partial class Program
{
}
#pragma warning restore CA1050
