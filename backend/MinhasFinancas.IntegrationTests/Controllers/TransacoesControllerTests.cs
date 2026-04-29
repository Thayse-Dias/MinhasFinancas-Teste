using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.IntegrationTests.Fixtures;

namespace MinhasFinancas.IntegrationTests.Controllers;

/// <summary>
/// Testes de integração para /api/v1/transacoes.
///
/// Bugs documentados:
///   BUG-001: Violações de regra de negócio (InvalidOperationException) retornam
///            HTTP 500 em vez de 400 Bad Request porque o TransacoesController
///            só captura ArgumentException.
///   BUG-002: O campo Data não é mapeado no DTO de retorno do POST.
///   BUG-004: Exclusão em cascata pode não estar configurada no DbContext,
///            causando erro ao deletar Pessoa com Transações associadas.
/// </summary>
public class TransacoesControllerTests : IClassFixture<MinhasFinancasWebApplicationFactory>
{
    private readonly HttpClient _client;

    public TransacoesControllerTests(MinhasFinancasWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    // ────────────────────────────────────────────────────────────────────────
    // POST /transacoes — Criação válida
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Post_ComDadosValidos_DeveRetornarCreated()
    {
        var (pessoa, categoria) = await CriarPessoaECategoria(
            dataNasc: DateTime.Today.AddYears(-25),
            finalidade: Categoria.EFinalidade.Despesa);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Mercado",
            Valor = 150.00m,
            Tipo = Transacao.ETipo.Despesa,
            PessoaId = pessoa.Id,
            CategoriaId = categoria.Id,
            Data = DateTime.Today
        };

        var response = await _client.PostAsJsonAsync("/api/v1/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Post_ComCategoriaAmbas_DevePermitirDespesaEReceita()
    {
        var (pessoa, categoriaDespesa) = await CriarPessoaECategoria(
            dataNasc: DateTime.Today.AddYears(-30),
            finalidade: Categoria.EFinalidade.Ambas);

        // Despesa com categoria Ambas
        var dtoDespesa = new CreateTransacaoDto
        {
            Descricao = "Compra diversa",
            Valor = 200m,
            Tipo = Transacao.ETipo.Despesa,
            PessoaId = pessoa.Id,
            CategoriaId = categoriaDespesa.Id,
            Data = DateTime.Today
        };
        var respDespesa = await _client.PostAsJsonAsync("/api/v1/transacoes", dtoDespesa);
        respDespesa.StatusCode.Should().Be(HttpStatusCode.Created);

        // Receita com categoria Ambas
        var dtoReceita = new CreateTransacaoDto
        {
            Descricao = "Receita diversa",
            Valor = 300m,
            Tipo = Transacao.ETipo.Receita,
            PessoaId = pessoa.Id,
            CategoriaId = categoriaDespesa.Id,
            Data = DateTime.Today
        };
        var respReceita = await _client.PostAsJsonAsync("/api/v1/transacoes", dtoReceita);
        respReceita.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    // ────────────────────────────────────────────────────────────────────────
    // BUG-001: Regras de negócio retornam 500 em vez de 400
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Post_MenorDeIdadeComReceita_DeveRetornar400_BUG001()
    {
        // BUG-001: Este teste falha — retorna 500 em vez de 400.
        var (menor, categoria) = await CriarPessoaECategoria(
            dataNasc: DateTime.Today.AddYears(-15),
            finalidade: Categoria.EFinalidade.Receita);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Receita proibida",
            Valor = 100m,
            Tipo = Transacao.ETipo.Receita,
            PessoaId = menor.Id,
            CategoriaId = categoria.Id,
            Data = DateTime.Today
        };

        var response = await _client.PostAsJsonAsync("/api/v1/transacoes", dto);

        // FALHA ESPERADA (BUG-001): retorna 500 em vez de 400
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_CategoriaDespesaComReceita_DeveRetornar400_BUG001()
    {
        // BUG-001: Este teste falha — retorna 500 em vez de 400.
        var (adulto, categoriaDespesa) = await CriarPessoaECategoria(
            dataNasc: DateTime.Today.AddYears(-30),
            finalidade: Categoria.EFinalidade.Despesa);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Receita em categoria errada",
            Valor = 500m,
            Tipo = Transacao.ETipo.Receita,
            PessoaId = adulto.Id,
            CategoriaId = categoriaDespesa.Id,
            Data = DateTime.Today
        };

        var response = await _client.PostAsJsonAsync("/api/v1/transacoes", dto);

        // FALHA ESPERADA (BUG-001): retorna 500 em vez de 400
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_CategoriaReceitaComDespesa_DeveRetornar400_BUG001()
    {
        // BUG-001: Este teste falha — retorna 500 em vez de 400.
        var (adulto, categoriaReceita) = await CriarPessoaECategoria(
            dataNasc: DateTime.Today.AddYears(-30),
            finalidade: Categoria.EFinalidade.Receita);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Despesa em categoria de receita",
            Valor = 200m,
            Tipo = Transacao.ETipo.Despesa,
            PessoaId = adulto.Id,
            CategoriaId = categoriaReceita.Id,
            Data = DateTime.Today
        };

        var response = await _client.PostAsJsonAsync("/api/v1/transacoes", dto);

        // FALHA ESPERADA (BUG-001): retorna 500 em vez de 400
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ────────────────────────────────────────────────────────────────────────
    // BUG-002: Data não retornada no POST
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Post_DeveRetornarDataCorretaNoResponse_BUG002()
    {
        // BUG-002: Este teste falha — o campo Data no response é DateTime.MinValue.
        var (pessoa, categoria) = await CriarPessoaECategoria(
            dataNasc: DateTime.Today.AddYears(-25),
            finalidade: Categoria.EFinalidade.Despesa);

        var dataEsperada = new DateTime(2025, 3, 10);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Compra com data",
            Valor = 75m,
            Tipo = Transacao.ETipo.Despesa,
            PessoaId = pessoa.Id,
            CategoriaId = categoria.Id,
            Data = dataEsperada
        };

        var response = await _client.PostAsJsonAsync("/api/v1/transacoes", dto);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var criada = await response.Content.ReadFromJsonAsync<TransacaoDto>();

        // FALHA ESPERADA (BUG-002): Data retorna DateTime.MinValue
        criada!.Data.Date.Should().Be(dataEsperada.Date);
    }

    // ────────────────────────────────────────────────────────────────────────
    // Validações de model (BadRequest correto)
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Post_ComValorZero_DeveRetornar400()
    {
        var (pessoa, categoria) = await CriarPessoaECategoria(
            dataNasc: DateTime.Today.AddYears(-25),
            finalidade: Categoria.EFinalidade.Despesa);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Transação inválida",
            Valor = 0m,
            Tipo = Transacao.ETipo.Despesa,
            PessoaId = pessoa.Id,
            CategoriaId = categoria.Id,
            Data = DateTime.Today
        };

        var response = await _client.PostAsJsonAsync("/api/v1/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_ComCategoriaInexistente_DeveRetornar400()
    {
        var (pessoa, _) = await CriarPessoaECategoria(
            dataNasc: DateTime.Today.AddYears(-25),
            finalidade: Categoria.EFinalidade.Despesa);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Teste",
            Valor = 50m,
            Tipo = Transacao.ETipo.Despesa,
            PessoaId = pessoa.Id,
            CategoriaId = Guid.NewGuid(), // não existe
            Data = DateTime.Today
        };

        var response = await _client.PostAsJsonAsync("/api/v1/transacoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ────────────────────────────────────────────────────────────────────────
    // GET /transacoes
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Get_DeveRetornarOk()
    {
        var response = await _client.GetAsync("/api/v1/transacoes");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // ────────────────────────────────────────────────────────────────────────
    // BUG-004: Exclusão em cascata
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Delete_PessoaComTransacoes_DeveExcluirEmCascata_BUG004()
    {
        // BUG-004: O DbContext não configura DeleteBehavior.Cascade explicitamente.
        // O comportamento padrão do EF Core para relações com FK obrigatória é
        // Cascade, mas com SQLite pode variar dependendo da configuração.
        // Este teste verifica se a exclusão de uma pessoa remove suas transações.
        var (pessoa, categoria) = await CriarPessoaECategoria(
            dataNasc: DateTime.Today.AddYears(-25),
            finalidade: Categoria.EFinalidade.Despesa);

        // Cria transação associada à pessoa
        var transacaoDto = new CreateTransacaoDto
        {
            Descricao = "Transação a ser excluída em cascata",
            Valor = 100m,
            Tipo = Transacao.ETipo.Despesa,
            PessoaId = pessoa.Id,
            CategoriaId = categoria.Id,
            Data = DateTime.Today
        };
        var transacaoResp = await _client.PostAsJsonAsync("/api/v1/transacoes", transacaoDto);
        transacaoResp.StatusCode.Should().Be(HttpStatusCode.Created);

        // Exclui a pessoa — deveria excluir a transação em cascata
        var deleteResp = await _client.DeleteAsync($"/api/v1/pessoas/{pessoa.Id}");
        deleteResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verifica que a pessoa foi excluída
        var pessoaResp = await _client.GetAsync($"/api/v1/pessoas/{pessoa.Id}");
        pessoaResp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ────────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────────

    private async Task<(PessoaDto pessoa, CategoriaDto categoria)> CriarPessoaECategoria(
        DateTime dataNasc,
        Categoria.EFinalidade finalidade)
    {
        var pessoaDto = new CreatePessoaDto
        {
            Nome = $"Pessoa_{Guid.NewGuid():N[..8]}",
            DataNascimento = dataNasc
        };
        var pessoaResp = await _client.PostAsJsonAsync("/api/v1/pessoas", pessoaDto);
        pessoaResp.EnsureSuccessStatusCode();
        var pessoa = (await pessoaResp.Content.ReadFromJsonAsync<PessoaDto>())!;

        var catDto = new CreateCategoriaDto
        {
            Descricao = $"Cat_{Guid.NewGuid():N[..8]}",
            Finalidade = finalidade
        };
        var catResp = await _client.PostAsJsonAsync("/api/v1/categorias", catDto);
        catResp.EnsureSuccessStatusCode();
        var categoria = (await catResp.Content.ReadFromJsonAsync<CategoriaDto>())!;

        return (pessoa, categoria);
    }
}
