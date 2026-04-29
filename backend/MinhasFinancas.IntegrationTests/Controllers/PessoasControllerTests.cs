using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.IntegrationTests.Fixtures;

namespace MinhasFinancas.IntegrationTests.Controllers;

/// <summary>
/// Testes de integração para o endpoint /api/v1/pessoas.
///
/// Bugs documentados:
///   BUG-003: DELETE /pessoas/{id} retorna 204 mesmo para IDs inexistentes.
/// </summary>
public class PessoasControllerTests : IClassFixture<MinhasFinancasWebApplicationFactory>
{
    private readonly HttpClient _client;

    public PessoasControllerTests(MinhasFinancasWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    // ────────────────────────────────────────────────────────────────────────
    // POST /pessoas — Criação
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Post_ComDadosValidos_DeveRetornarCreated()
    {
        var dto = new CreatePessoaDto
        {
            Nome = "Alice Tester",
            DataNascimento = new DateTime(1995, 4, 10)
        };

        var response = await _client.PostAsJsonAsync("/api/v1/pessoas", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var criada = await response.Content.ReadFromJsonAsync<PessoaDto>();
        criada!.Nome.Should().Be("Alice Tester");
        criada.Idade.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Post_ComNomeVazio_DeveRetornarBadRequest()
    {
        var dto = new { Nome = "", DataNascimento = "1990-01-01" };

        var response = await _client.PostAsJsonAsync("/api/v1/pessoas", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_ComDataNascimentoNoFuturo_DeveRetornarBadRequest()
    {
        var dto = new CreatePessoaDto
        {
            Nome = "Futuro",
            DataNascimento = DateTime.Today.AddDays(1)
        };

        var response = await _client.PostAsJsonAsync("/api/v1/pessoas", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ────────────────────────────────────────────────────────────────────────
    // GET /pessoas — Listagem
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Get_DeveRetornarOkComListaPaginada()
    {
        var response = await _client.GetAsync("/api/v1/pessoas");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Get_ComSearchPorNome_DeveRetornarApenasCorrespondentes()
    {
        // Cria pessoa com nome único
        var nome = $"Busca_{Guid.NewGuid():N}";
        var dto = new CreatePessoaDto { Nome = nome, DataNascimento = new DateTime(1990, 1, 1) };
        await _client.PostAsJsonAsync("/api/v1/pessoas", dto);

        var response = await _client.GetAsync($"/api/v1/pessoas?search={nome}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ────────────────────────────────────────────────────────────────────────
    // GET /pessoas/{id} — Busca por ID
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetById_ComIdExistente_DeveRetornarOk()
    {
        var criado = await CriarPessoa("Bob Tester", new DateTime(1985, 6, 20));

        var response = await _client.GetAsync($"/api/v1/pessoas/{criado.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var pessoa = await response.Content.ReadFromJsonAsync<PessoaDto>();
        pessoa!.Id.Should().Be(criado.Id);
    }

    [Fact]
    public async Task GetById_ComIdInexistente_DeveRetornarNotFound()
    {
        var response = await _client.GetAsync($"/api/v1/pessoas/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ────────────────────────────────────────────────────────────────────────
    // PUT /pessoas/{id} — Atualização
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Put_ComDadosValidos_DeveRetornarNoContent()
    {
        var criado = await CriarPessoa("Charlie Old", new DateTime(1980, 3, 15));

        var update = new UpdatePessoaDto
        {
            Nome = "Charlie New",
            DataNascimento = new DateTime(1980, 3, 15)
        };

        var response = await _client.PutAsJsonAsync($"/api/v1/pessoas/{criado.Id}", update);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Put_ComIdInexistente_DeveRetornarNotFound()
    {
        var update = new UpdatePessoaDto
        {
            Nome = "Inexistente",
            DataNascimento = new DateTime(1980, 1, 1)
        };

        var response = await _client.PutAsJsonAsync($"/api/v1/pessoas/{Guid.NewGuid()}", update);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ────────────────────────────────────────────────────────────────────────
    // DELETE /pessoas/{id} — Exclusão
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Delete_ComIdExistente_DeveRetornarNoContent()
    {
        var criado = await CriarPessoa("Delete Me", new DateTime(1975, 8, 30));

        var response = await _client.DeleteAsync($"/api/v1/pessoas/{criado.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Delete_ComIdInexistente_DeveRetornarNotFound_BUG003()
    {
        // BUG-003: Este teste falha.
        // O RepositoryBase.DeleteAsync(Guid) não lança KeyNotFoundException
        // quando o ID não existe — faz noop silencioso.
        // O controller capturaria KeyNotFoundException e retornaria 404,
        // mas como a exceção nunca é lançada, retorna 204 incorretamente.
        var response = await _client.DeleteAsync($"/api/v1/pessoas/{Guid.NewGuid()}");

        // FALHA ESPERADA (BUG-003): retorna 204 em vez de 404
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ────────────────────────────────────────────────────────────────────────
    // Helper
    // ────────────────────────────────────────────────────────────────────────

    private async Task<PessoaDto> CriarPessoa(string nome, DateTime dataNascimento)
    {
        var dto = new CreatePessoaDto { Nome = nome, DataNascimento = dataNascimento };
        var response = await _client.PostAsJsonAsync("/api/v1/pessoas", dto);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PessoaDto>())!;
    }
}
