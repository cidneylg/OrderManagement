using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OrderManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace OrderManagement.IntegrationTests;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;

    public CustomWebApplicationFactory()
    {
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
        builder.ConfigureAppConfiguration((_, configurationBuilder) =>
        {
            configurationBuilder.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = "IntegrationTest",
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
            _connection.Dispose();
        }
    }
}
