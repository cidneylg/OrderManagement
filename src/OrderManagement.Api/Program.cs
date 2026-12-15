using OrderManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Products;
using OrderManagement.Infrastructure.Persistence.Repositories;
using OrderManagement.Infrastructure.Caching;
using OrderManagement.Application.Products.CreateProduct;
using OrderManagement.Application.Products.GetProduct;
using OrderManagement.Application.Products.UpdateProduct;
using OrderManagement.Application.Products.DeleteProduct;
using OrderManagement.Application.Common;
using OrderManagement.Application.Customers;
using OrderManagement.Application.Customers.CreateCustomer;
using OrderManagement.Application.Customers.GetCustomer;
using OrderManagement.Application.Orders;
using OrderManagement.Application.Orders.PlaceOrder;
using OrderManagement.Application.Orders.GetOrder;
using OrderManagement.Application.Orders.CancelOrder;
using OrderManagement.Api.Common.Exceptions;
using System.Diagnostics;
using OrderManagement.Api.HealthChecks;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using OrderManagement.Api.Authentication;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Services

// API and error handling
builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance
            ??= context.HttpContext.Request.Path;
        context.ProblemDetails.Extensions["traceId"] = 
            Activity.Current?.Id 
            ?? context.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddExceptionHandler<NotFoundExceptionHandler>();
builder.Services.AddExceptionHandler<ConflictExceptionHandler>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Health checks
builder.Services
    .AddHealthChecks()
        .AddCheck<SqlServerHealthCheck>("sqlserver", tags: ["ready"]);

// Database and persistence
var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "The DefaultConnection connection string is missing.");
builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Distributed caching
var redisConnectionString =
    builder.Configuration.GetConnectionString("Redis")
        ?? throw new InvalidOperationException(
            "The Redis connection string is missing.");
builder.Services.AddStackExchangeRedisCache(
    options =>
    {
        options.ConfigurationOptions =
            ConfigurationOptions.Parse(redisConnectionString);
        options.ConfigurationOptions.ConnectTimeout = 1000;
        options.ConfigurationOptions.AsyncTimeout = 1000;
        options.ConfigurationOptions.SyncTimeout = 1000;
        options.ConfigurationOptions.ConnectRetry = 1;
        options.ConfigurationOptions.BacklogPolicy = BacklogPolicy.FailFast;
        options.InstanceName = "OrderManagement:";
    });
builder.Services.AddScoped<IProductCache, RedisProductCache>();

// Application handlers
builder.Services.AddScoped<CreateProductHandler>();
builder.Services.AddScoped<GetProductByIdHandler>();
builder.Services.AddScoped<GetAllProductsHandler>();
builder.Services.AddScoped<UpdateProductHandler>();
builder.Services.AddScoped<DeleteProductHandler>();
builder.Services.AddScoped<PlaceOrderHandler>();
builder.Services.AddScoped<CancelOrderHandler>();
builder.Services.AddScoped<GetAllOrdersHandler>();
builder.Services.AddScoped<GetOrderByIdHandler>();
builder.Services.AddScoped<GetOrdersByCustomerIdHandler>();
builder.Services.AddScoped<CreateCustomerHandler>();
builder.Services.AddScoped<GetCustomerByIdHandler>();
builder.Services.AddScoped<GetAllCustomersHandler>();

// Authentication and authorization
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
        .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer),
            "Jwt:Issuer is required.")
        .Validate(options => !string.IsNullOrWhiteSpace(options.Audience),
            "Jwt:Audience is required.")
        .Validate(options => !string.IsNullOrWhiteSpace(options.SigningKey),
            "Jwt:SigningKey is required.")
        .Validate(options => options.SigningKey is { Length: >= 32 },
            "Jwt:SigningKey must contain at least 32 characters.")
        .Validate(options => options.ExpirationMinutes > 0,
            "Jwt:ExpirationMinutes must be greater than zero.")
    .ValidateOnStart();
builder.Services.AddSingleton<JwtTokenService>();
var jwtOptions = builder.Configuration
                    .GetRequiredSection(JwtOptions.SectionName)
                    .Get<JwtOptions>()
                    ?? throw new InvalidOperationException(
                        "The Jwt configuration section is missing.");
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        "AdminOnly",
        policy => policy.RequireRole("Admin"));
});

// HTTP request pipeline
var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks(
    "/health/live",
    new HealthCheckOptions
    {
        Predicate = _ => false
    });

app.MapHealthChecks(
    "/health/ready",
    new HealthCheckOptions
    {
        Predicate = healthCheck => healthCheck.Tags.Contains("ready")
    });

app.MapControllers();

app.Run();

public partial class Program;
