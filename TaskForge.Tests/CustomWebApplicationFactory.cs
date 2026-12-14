using System.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TaskForge.Api;
using TaskForge.Infrastructure.Persistence;

namespace TaskForge.Tests;

/// <summary>
/// Boots the real API in-memory (TestServer) against a private SQLite
/// in-memory database, so integration tests exercise routing, model binding,
/// authentication, MediatR pipelines, EF Core and the outbox exactly as
/// production does — without opening a socket.
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>, IDisposable
{
    private readonly SqliteConnection _connection;
    private bool _disposed;

    public CustomWebApplicationFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<TaskForgeDbContext>>();
            services.RemoveAll<TaskForgeDbContext>();

            services.AddDbContext<TaskForgeDbContext>(options => options.UseSqlite(_connection));

            var provider = services.BuildServiceProvider();

            using var scope = provider.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<TaskForgeDbContext>();

            db.Database.EnsureCreated();
        });
    }

    public new void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _connection.Dispose();

        base.Dispose();

        GC.SuppressFinalize(this);
    }
}
