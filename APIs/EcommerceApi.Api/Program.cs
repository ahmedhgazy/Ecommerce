using EcommerceApi.Api.Middleware;
using EcommerceApi.Application;
using EcommerceApi.Infrastructure;
using EcommerceApi.Infrastructure.Data;
using EcommerceApi.Application.Interfaces;
using EcommerceApi.Infrastructure.Services;
using Scalar.AspNetCore;

using Serilog;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add Serilog
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration));

// Add services to the container
builder.Services.AddControllers(options => 
{
    options.Filters.Add<EcommerceApi.Api.Filters.UserActionLoggingFilter>();
});
builder.Services.AddSignalR();
builder.Services.AddScoped<EcommerceApi.Application.Interfaces.INotificationService, EcommerceApi.Api.Services.NotificationService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IPaymentService, StripePaymentService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<DbInitializer>();



builder.Services.AddMemoryCache();

// Add Swagger/OpenAPI (Swashbuckle) - enabled for all environments so the UI is public when published
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Ecommerce API", Version = "v1" });
});

// Keep Scalar's OpenAPI helpers if needed by other parts of the project
builder.Services.AddOpenApi();

// Add Application and Infrastructure layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policy =>
    {
        policy.WithOrigins(
                "http://localhost:4200",
                "https://localhost:4200",
                "http://localhost:4000",
                "https://localhost:4000",
                "http://admin-panel.tryasp.net",
                "https://admin-panel.tryasp.net",
                "https://exclusive-e-store.netlify.app"
                )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();

// Configure the HTTP request pipeline
// Always enable Swagger UI so it's publicly available when published
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Ecommerce API V1");
    // Serve the UI at /swagger (so it doesn't override the app root)
    c.RoutePrefix = "swagger";
});

if (app.Environment.IsDevelopment())
{
    // Map Scalar-specific OpenAPI endpoints in development as well
    app.MapOpenApi();
    app.MapScalarApiReference();

    // Data Seeding
    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        try
        {
            var dbInitializer = services.GetRequiredService<DbInitializer>();
            await dbInitializer.SeedAsync();
        }
        catch (Exception ex)
        {
            var logger = services.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "An error occurred while seeding the database.");
        }
    }
}

app.UseGlobalExceptionHandler();

app.UseHttpsRedirection();

app.UseCors("AllowAngularApp");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<EcommerceApi.Api.Hubs.NotificationHub>("/notificationHub");

// for angular routing
app.MapFallbackToFile("index.html");

app.Run();
