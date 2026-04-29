using FluentAssertions;
using MinhasFinancas.Domain.Entities;

namespace MinhasFinancas.UnitTests.Domain;

/// <summary>
/// Testes unitários para a entidade Categoria.
/// Valida o método PermiteTipo conforme a finalidade.
/// </summary>
public class CategoriaTests
{
    // ────────────────────────────────────────────────────────────────────────
    // Categoria de Despesa
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void PermiteTipo_CategoriaDespesa_PermiteTransacaoDespesa()
    {
        var categoria = new Categoria
        {
            Descricao = "Alimentação",
            Finalidade = Categoria.EFinalidade.Despesa
        };

        categoria.PermiteTipo(Transacao.ETipo.Despesa).Should().BeTrue();
    }

    [Fact]
    public void PermiteTipo_CategoriaDespesa_NaoPermiteTransacaoReceita()
    {
        var categoria = new Categoria
        {
            Descricao = "Alimentação",
            Finalidade = Categoria.EFinalidade.Despesa
        };

        categoria.PermiteTipo(Transacao.ETipo.Receita).Should().BeFalse();
    }

    // ────────────────────────────────────────────────────────────────────────
    // Categoria de Receita
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void PermiteTipo_CategoriaReceita_PermiteTransacaoReceita()
    {
        var categoria = new Categoria
        {
            Descricao = "Salário",
            Finalidade = Categoria.EFinalidade.Receita
        };

        categoria.PermiteTipo(Transacao.ETipo.Receita).Should().BeTrue();
    }

    [Fact]
    public void PermiteTipo_CategoriaReceita_NaoPermiteTransacaoDespesa()
    {
        var categoria = new Categoria
        {
            Descricao = "Salário",
            Finalidade = Categoria.EFinalidade.Receita
        };

        categoria.PermiteTipo(Transacao.ETipo.Despesa).Should().BeFalse();
    }

    // ────────────────────────────────────────────────────────────────────────
    // Categoria de Ambas
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void PermiteTipo_CategoriaAmbas_PermiteTransacaoDespesa()
    {
        var categoria = new Categoria
        {
            Descricao = "Geral",
            Finalidade = Categoria.EFinalidade.Ambas
        };

        categoria.PermiteTipo(Transacao.ETipo.Despesa).Should().BeTrue();
    }

    [Fact]
    public void PermiteTipo_CategoriaAmbas_PermiteTransacaoReceita()
    {
        var categoria = new Categoria
        {
            Descricao = "Geral",
            Finalidade = Categoria.EFinalidade.Ambas
        };

        categoria.PermiteTipo(Transacao.ETipo.Receita).Should().BeTrue();
    }
}
