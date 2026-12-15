using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Testcontainers.Redis;

namespace OrderManagement.IntegrationTests;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;
    private readonly RedisContainer _redisContainer;

    public CustomWebApplicationFactory()
    {
        _redisContainer = new RedisBuilder("redis:latest").Build();
                _redisContainer.StartAsync()
            .GetAwaiter()
            .GetResult();

        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            var dbContextOptionsDescriptor = 
                services.SingleOrDefault(
                    descriptor => 
                        descriptor.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
        
            if(dbContextOptionsDescriptor is  not null)
            {
                services.Remove(dbContextOptionsDescriptor);
            }

            var dbContextConfigurationDescriptor = 
                services.SingleOrDefault(
                    descriptor => 
                        descriptor.ServiceType == typeof(
                            IDbContextOptionsConfiguration<ApplicationDbContext>));

            if(dbContextConfigurationDescriptor is not null)
            {
                services.Remove(dbContextConfigurationDescriptor);
            }

            services.AddDbContext<ApplicationDbContext>(
                options =>
                {
                    options.UseSqlite(_connection);
                });
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration((configurationBuilder) =>
        {
            configurationBuilder.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = "IntegrationTest",
                    ["ConnectionStrings:Redis"] = _redisContainer.GetConnectionString(),
                    ["Jwt:Issuer"] = "OrderManagement.IntegrationTests",
                    ["Jwt:Audience"] = "OrderManagement.IntegrationTests",
                    ["Jwt:SigningKey"] = "integration-test-only-signing-key-1234567890",
                    ["Jwt:ExpirationMinutes"] = "15"
                });
        });

        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        dbContext.Database.EnsureCreated();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _redisContainer.DisposeAsync()
                .AsTask()
                .GetAwaiter()
                .GetResult();

            _connection.Dispose();
        }
    }
}
