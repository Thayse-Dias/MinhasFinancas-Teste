using FluentAssertions;
using MinhasFinancas.Domain.Entities;

namespace MinhasFinancas.UnitTests.Domain;

/// <summary>
/// Testes unitários para a entidade Pessoa.
/// Valida o cálculo de idade e a regra de maioridade.
/// </summary>
public class PessoaTests
{
    // ────────────────────────────────────────────────────────────────────────
    // Cálculo de idade
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Idade_DeveSerCalculadaCorretamente_ParaPessoaComAniversarioJaPassado()
    {
        var pessoa = new Pessoa
        {
            Nome = "Ana",
            DataNascimento = DateTime.Today.AddYears(-25).AddDays(-1)
        };

        pessoa.Idade.Should().Be(25);
    }

    [Fact]
    public void Idade_DeveSerCalculadaCorretamente_QuandoAniversarioEHoje()
    {
        var pessoa = new Pessoa
        {
            Nome = "Bruno",
            DataNascimento = DateTime.Today.AddYears(-18)
        };

        pessoa.Idade.Should().Be(18);
    }

    [Fact]
    public void Idade_DeveSerMenorQueAnosCorridos_QuandoAniversarioAindaNaoOcorreuEsteAno()
    {
        // Nasce amanhã do ano em que completaria 18 → ainda tem 17
        var pessoa = new Pessoa
        {
            Nome = "Carlos",
            DataNascimento = DateTime.Today.AddYears(-18).AddDays(1)
        };

        pessoa.Idade.Should().Be(17);
    }

    // ────────────────────────────────────────────────────────────────────────
    // EhMaiorDeIdade
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void EhMaiorDeIdade_DeveRetornarTrue_ParaPessoaCom18Anos()
    {
        var pessoa = new Pessoa
        {
            Nome = "Daniela",
            DataNascimento = DateTime.Today.AddYears(-18)
        };

        pessoa.EhMaiorDeIdade().Should().BeTrue();
    }

    [Fact]
    public void EhMaiorDeIdade_DeveRetornarTrue_ParaPessoaComMaisDe18Anos()
    {
        var pessoa = new Pessoa
        {
            Nome = "Eduardo",
            DataNascimento = DateTime.Today.AddYears(-30)
        };

        pessoa.EhMaiorDeIdade().Should().BeTrue();
    }

    [Fact]
    public void EhMaiorDeIdade_DeveRetornarFalse_ParaPessoaCom17Anos()
    {
        var pessoa = new Pessoa
        {
            Nome = "Fernanda",
            DataNascimento = DateTime.Today.AddYears(-17)
        };

        pessoa.EhMaiorDeIdade().Should().BeFalse();
    }

    [Fact]
    public void EhMaiorDeIdade_DeveRetornarFalse_ParaPessoaCom0Anos()
    {
        var pessoa = new Pessoa
        {
            Nome = "Bebê",
            DataNascimento = DateTime.Today
        };

        pessoa.EhMaiorDeIdade().Should().BeFalse();
    }

    [Fact]
    public void EhMaiorDeIdade_DeveRetornarFalse_ParaPessoaQueCompletara18AnosAmanha()
    {
        var pessoa = new Pessoa
        {
            Nome = "Gabi",
            DataNascimento = DateTime.Today.AddYears(-18).AddDays(1)
        };

        pessoa.EhMaiorDeIdade().Should().BeFalse();
    }
}
