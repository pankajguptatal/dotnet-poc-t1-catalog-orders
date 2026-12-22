using System.Diagnostics;
using ShopLite.Api.Catalog.Endpoints;
using ShopLite.Api.Catalog.Options;
using ShopLite.Api.Common;

var builder = WebApplication.CreateBuilder(args);

// ---------- configuration / options (fail at startup on bad config, not on first request)
builder.Services.AddOptions<CatalogOptions>()
    .BindConfiguration(CatalogOptions.SectionName)
    .ValidateDataAnnotations()
    .Validate(o => o.DefaultPageSize <= o.MaxPageSize, "Catalog:DefaultPageSize must be <= Catalog:MaxPageSize")
    .ValidateOnStart();

// ---------- infrastructure
// T1.12: AddDbContext<CatalogDbContext>(...) goes here.
builder.Services.AddSingleton(TimeProvider.System);   // .NET 8 built-in clock; tests can pass a fake TimeProvider

// ---------- application services
builder.Services.AddScoped<ICurrentUser, DemoCurrentUser>();   // Week 3: replaced by a JWT-based implementation

// ---------- web concerns
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = ctx =>
        ctx.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<ShopLiteExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
    options.SwaggerDoc("v1", new() { Title = "ShopLite API", Version = "v1" }));
builder.Services.AddHealthChecks();   // T1.12: .AddDbContextCheck<CatalogDbContext>()

var app = builder.Build();

// ---------- pipeline (order matters: exception handler first so it wraps everything)
app.UseExceptionHandler();
app.UseStatusCodePages();   // bare 404/405 responses get a ProblemDetails body

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();   // dev runs on plain http:5080 so the Vite proxy (Week 2) can call it
}

// ---------- endpoints
app.MapCatalogEndpoints();
app.MapHealthChecks("/health");

await app.RunAsync();

// Exposed so WebApplicationFactory<Program> can host the app in integration tests (Week 3).
// It must live in the global namespace to match the compiler-generated top-level Program class.
#pragma warning disable CA1050 // Declare types in namespaces
public partial class Program
{
}
#pragma warning restore CA1050
