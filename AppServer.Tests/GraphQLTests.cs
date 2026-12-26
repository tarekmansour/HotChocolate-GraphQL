using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AppServer.Tests;

public class GraphQLTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void Migrations_MatchTheModel()
    {
        using var context = factory.Services
            .GetRequiredService<IDbContextFactory<ApplicationDbContext>>()
            .CreateDbContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Orders_ReturnTheirVehicles()
    {
        // An in-memory SQLite database replaces SQL Server for the test.
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        using (var context = new ApplicationDbContext(options))
        {
            context.Database.EnsureCreated();
        }

        using var app = factory.WithWebHostBuilder(host => host.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton<IDbContextFactory<ApplicationDbContext>>(new SqliteFactory(options)))));

        var response = await app.CreateClient()
            .PostAsJsonAsync("/graphql", new { query = "{ orders { name vehicles { make } } }" });
        var body = await response.Content.ReadAsStringAsync();

        using var json = JsonDocument.Parse(body);
        Assert.False(json.RootElement.TryGetProperty("errors", out _), body);
        var order = Assert.Single(json.RootElement.GetProperty("data").GetProperty("orders").EnumerateArray());
        Assert.Equal("NewOrder-124", order.GetProperty("name").GetString());
        Assert.Equal(2, order.GetProperty("vehicles").GetArrayLength());
    }

    private sealed class SqliteFactory(DbContextOptions<ApplicationDbContext> options) : IDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext() => new(options);
    }
}
