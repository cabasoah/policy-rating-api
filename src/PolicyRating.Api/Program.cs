using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using PolicyRating.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
    // Report validation errors under JSON names (driverAge), not C# names (DriverAge).
    options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
// Read the connection string when the context is built, so test hosts can override it.
builder.Services.AddDbContext<RatingDbContext>((sp, options) =>
    options.UseSqlite(sp.GetRequiredService<IConfiguration>().GetConnectionString("Rating")));

var app = builder.Build();

// No migrations, to keep the project small: create the schema and seed rates on startup.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<RatingDbContext>().Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapControllers();

app.Run();

public partial class Program;
