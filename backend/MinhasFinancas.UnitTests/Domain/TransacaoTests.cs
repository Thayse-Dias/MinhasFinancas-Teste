using FluentAssertions;
using MinhasFinancas.Domain.Entities;

namespace MinhasFinancas.UnitTests.Domain;

/// <summary>
/// Testes unitários para as regras de negócio da entidade Transacao.
///
/// Regras validadas:
///   1. Menor de 18 anos NÃO pode ter Receita.
///   2. Categoria só pode ser usada conforme sua finalidade.
/// </summary>
public class TransacaoTests
{
    // ────────────────────────────────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────────────────────────────────

    private static Pessoa CriarPessoaMaiorDeIdade(string nome = "Adulto") => new()
    {
        Nome = nome,
        DataNascimento = DateTime.Today.AddYears(-25)
    };

    private static Pessoa CriarPessoaMenorDeIdade(string nome = "Menor") => new()
    {
        Nome = nome,
        DataNascimento = DateTime.Today.AddYears(-15)
    };

    private static Categoria CriarCategoria(Categoria.EFinalidade finalidade, string descricao = "Cat") => new()
    {
        Descricao = descricao,
        Finalidade = finalidade
    };

    // ────────────────────────────────────────────────────────────────────────
    // Regra: Menor de idade não pode ter Receita
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void AtribuirPessoa_MenorDeIdade_ComTipoDespesa_NaoDeveLancarExcecao()
    {
        var transacao = new Transacao
        {
            Descricao = "Mesada",
            Valor = 50m,
            Tipo = Transacao.ETipo.Despesa
        };

        var acao = () => transacao.Pessoa = CriarPessoaMenorDeIdade();

        acao.Should().NotThrow();
    }

    [Fact]
    public void AtribuirPessoa_MenorDeIdade_ComTipoReceita_DeveLancarInvalidOperationException()
    {
        var transacao = new Transacao
        {
            Descricao = "Trabalho",
            Valor = 100m,
            Tipo = Transacao.ETipo.Receita
        };

        var acao = () => transacao.Pessoa = CriarPessoaMenorDeIdade();

        acao.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("*18*");
    }

    [Fact]
    public void AtribuirPessoa_MaiorDeIdade_ComTipoReceita_NaoDeveLancarExcecao()
    {
        var transacao = new Transacao
        {
            Descricao = "Salário",
            Valor = 3000m,
            Tipo = Transacao.ETipo.Receita
        };

        var acao = () => transacao.Pessoa = CriarPessoaMaiorDeIdade();

        acao.Should().NotThrow();
    }

    [Fact]
    public void AtribuirPessoa_PessoaQueCompletara18AnosAmanha_ComTipoReceita_DeveLancarExcecao()
    {
        // Tem exatamente 17 anos e 364 dias → ainda é menor
        var pessoaQuaseAdulta = new Pessoa
        {
            Nome = "Quase adulto",
            DataNascimento = DateTime.Today.AddYears(-18).AddDays(1)
        };

        var transacao = new Transacao
        {
            Descricao = "Freelance",
            Valor = 200m,
            Tipo = Transacao.ETipo.Receita
        };

        var acao = () => transacao.Pessoa = pessoaQuaseAdulta;

        acao.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void AtribuirPessoa_PessoaQueCompleta18AnosHoje_ComTipoReceita_NaoDeveLancarExcecao()
    {
        var pessoaQueCompletaHoje = new Pessoa
        {
            Nome = "Recém adulto",
            DataNascimento = DateTime.Today.AddYears(-18)
        };

        var transacao = new Transacao
        {
            Descricao = "Primeiro salário",
            Valor = 1500m,
            Tipo = Transacao.ETipo.Receita
        };

        var acao = () => transacao.Pessoa = pessoaQueCompletaHoje;

        acao.Should().NotThrow();
    }

    // ────────────────────────────────────────────────────────────────────────
    // Regra: Categoria só pode ser usada conforme finalidade
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void AtribuirCategoria_FinalidadeDespesa_ComTipoDespesa_NaoDeveLancarExcecao()
    {
        var transacao = new Transacao
        {
            Descricao = "Conta de luz",
            Valor = 120m,
            Tipo = Transacao.ETipo.Despesa
        };

        var acao = () => transacao.Categoria = CriarCategoria(Categoria.EFinalidade.Despesa);

        acao.Should().NotThrow();
    }

    [Fact]
    public void AtribuirCategoria_FinalidadeDespesa_ComTipoReceita_DeveLancarInvalidOperationException()
    {
        var transacao = new Transacao
        {
            Descricao = "Receita inválida",
            Valor = 500m,
            Tipo = Transacao.ETipo.Receita
        };

        var acao = () => transacao.Categoria = CriarCategoria(Categoria.EFinalidade.Despesa);

        acao.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("*despesa*");
    }

    [Fact]
    public void AtribuirCategoria_FinalidadeReceita_ComTipoReceita_NaoDeveLancarExcecao()
    {
        var transacao = new Transacao
        {
            Descricao = "Salário",
            Valor = 5000m,
            Tipo = Transacao.ETipo.Receita
        };

        var acao = () => transacao.Categoria = CriarCategoria(Categoria.EFinalidade.Receita);

        acao.Should().NotThrow();
    }

    [Fact]
    public void AtribuirCategoria_FinalidadeReceita_ComTipoDespesa_DeveLancarInvalidOperationException()
    {
        var transacao = new Transacao
        {
            Descricao = "Despesa inválida",
            Valor = 300m,
            Tipo = Transacao.ETipo.Despesa
        };

        var acao = () => transacao.Categoria = CriarCategoria(Categoria.EFinalidade.Receita);

        acao.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("*receita*");
    }

    [Fact]
    public void AtribuirCategoria_FinalidadeAmbas_ComTipoDespesa_NaoDeveLancarExcecao()
    {
        var transacao = new Transacao
        {
            Descricao = "Compra",
            Valor = 80m,
            Tipo = Transacao.ETipo.Despesa
        };

        var acao = () => transacao.Categoria = CriarCategoria(Categoria.EFinalidade.Ambas);

        acao.Should().NotThrow();
    }

    [Fact]
    public void AtribuirCategoria_FinalidadeAmbas_ComTipoReceita_NaoDeveLancarExcecao()
    {
        var transacao = new Transacao
        {
            Descricao = "Venda",
            Valor = 200m,
            Tipo = Transacao.ETipo.Receita
        };

        var acao = () => transacao.Categoria = CriarCategoria(Categoria.EFinalidade.Ambas);

        acao.Should().NotThrow();
    }

    // ────────────────────────────────────────────────────────────────────────
    // IDs são atualizados ao associar entidades
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public void AtribuirCategoria_DeveAtualizarCategoriaId()
    {
        var categoria = CriarCategoria(Categoria.EFinalidade.Despesa);
        categoria.Id = Guid.NewGuid(); // simula ID gerado

        var transacao = new Transacao
        {
            Descricao = "Compra",
            Valor = 50m,
            Tipo = Transacao.ETipo.Despesa
        };

        transacao.Categoria = categoria;

        transacao.CategoriaId.Should().Be(categoria.Id);
    }

    [Fact]
    public void AtribuirPessoa_DeveAtualizarPessoaId()
    {
        var pessoa = CriarPessoaMaiorDeIdade();
        pessoa.Id = Guid.NewGuid();

        var transacao = new Transacao
        {
            Descricao = "Salário",
            Valor = 3000m,
            Tipo = Transacao.ETipo.Receita
        };

        transacao.Pessoa = pessoa;

        transacao.PessoaId.Should().Be(pessoa.Id);
    }
}
