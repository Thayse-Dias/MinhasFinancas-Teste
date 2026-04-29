using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MinhasFinancas.Infrastructure.Data;

namespace MinhasFinancas.IntegrationTests.Fixtures;

/// <summary>
/// Factory customizada que substitui o banco SQLite por um banco em memória
/// para cada execução de teste, garantindo isolamento e velocidade.
/// </summary>
public class MinhasFinancasWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Remove o registro real do DbContext
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<MinhasFinancasDbContext>));

            if (descriptor != null)
                services.Remove(descriptor);

            // Adiciona InMemory com nome único por instância para isolamento
            var dbName = $"TestDb_{Guid.NewGuid()}";
            services.AddDbContext<MinhasFinancasDbContext>(options =>
            {
                options.UseInMemoryDatabase(dbName);
            });

            // Garante que o banco é criado antes dos testes
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<MinhasFinancasDbContext>();
            db.Database.EnsureCreated();
        });
    }
}
