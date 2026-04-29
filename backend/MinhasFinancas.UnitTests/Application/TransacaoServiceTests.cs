using FluentAssertions;
using Moq;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Application.Services;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.Interfaces;

namespace MinhasFinancas.UnitTests.Application;

/// <summary>
/// Testes unitários para TransacaoService.
///
/// Documenta bugs encontrados:
///   BUG-001: InvalidOperationException lançada pelo domínio não é capturada
///            pelo controller, retornando HTTP 500 em vez de 400.
///   BUG-002: O campo Data não é mapeado no retorno de CreateAsync.
/// </summary>
public class TransacaoServiceTests
{
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly Mock<IPessoaRepository> _pessoaRepoMock;
    private readonly Mock<ICategoriaRepository> _categoriaRepoMock;
    private readonly Mock<ITransacaoRepository> _transacaoRepoMock;
    private readonly TransacaoService _sut;

    public TransacaoServiceTests()
    {
        _uowMock = new Mock<IUnitOfWork>();
        _pessoaRepoMock = new Mock<IPessoaRepository>();
        _categoriaRepoMock = new Mock<ICategoriaRepository>();
        _transacaoRepoMock = new Mock<ITransacaoRepository>();

        _uowMock.Setup(u => u.Pessoas).Returns(_pessoaRepoMock.Object);
        _uowMock.Setup(u => u.Categorias).Returns(_categoriaRepoMock.Object);
        _uowMock.Setup(u => u.Transacoes).Returns(_transacaoRepoMock.Object);
        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        _sut = new TransacaoService(_uowMock.Object);
    }

    // ────────────────────────────────────────────────────────────────────────
    // Criação válida
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ComDadosValidos_DeveRetornarTransacaoDto()
    {
        var pessoaId = Guid.NewGuid();
        var categoriaId = Guid.NewGuid();

        var pessoa = new Pessoa { Nome = "João", DataNascimento = DateTime.Today.AddYears(-30) };
        pessoa.Id = pessoaId;

        var categoria = new Categoria { Descricao = "Alimentação", Finalidade = Categoria.EFinalidade.Despesa };
        categoria.Id = categoriaId;

        _pessoaRepoMock.Setup(r => r.GetByIdAsync(pessoaId)).ReturnsAsync(pessoa);
        _categoriaRepoMock.Setup(r => r.GetByIdAsync(categoriaId)).ReturnsAsync(categoria);
        _transacaoRepoMock.Setup(r => r.AddAsync(It.IsAny<Transacao>())).Returns(Task.CompletedTask);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Almoço",
            Valor = 30m,
            Tipo = Transacao.ETipo.Despesa,
            PessoaId = pessoaId,
            CategoriaId = categoriaId,
            Data = DateTime.Today
        };

        var resultado = await _sut.CreateAsync(dto);

        resultado.Should().NotBeNull();
        resultado.Descricao.Should().Be("Almoço");
        resultado.Valor.Should().Be(30m);
        resultado.Tipo.Should().Be(Transacao.ETipo.Despesa);
    }

    [Fact]
    public async Task CreateAsync_ComDadosValidos_DeveSalvarNoBancoDeDados()
    {
        var pessoaId = Guid.NewGuid();
        var categoriaId = Guid.NewGuid();

        var pessoa = new Pessoa { Nome = "Maria", DataNascimento = DateTime.Today.AddYears(-25) };
        pessoa.Id = pessoaId;

        var categoria = new Categoria { Descricao = "Salário", Finalidade = Categoria.EFinalidade.Receita };
        categoria.Id = categoriaId;

        _pessoaRepoMock.Setup(r => r.GetByIdAsync(pessoaId)).ReturnsAsync(pessoa);
        _categoriaRepoMock.Setup(r => r.GetByIdAsync(categoriaId)).ReturnsAsync(categoria);
        _transacaoRepoMock.Setup(r => r.AddAsync(It.IsAny<Transacao>())).Returns(Task.CompletedTask);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Salário mensal",
            Valor = 4000m,
            Tipo = Transacao.ETipo.Receita,
            PessoaId = pessoaId,
            CategoriaId = categoriaId,
            Data = DateTime.Today
        };

        await _sut.CreateAsync(dto);

        _uowMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    // ────────────────────────────────────────────────────────────────────────
    // Entidades não encontradas
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ComCategoriaInexistente_DeveLancarArgumentException()
    {
        var pessoaId = Guid.NewGuid();
        var categoriaId = Guid.NewGuid();

        _categoriaRepoMock.Setup(r => r.GetByIdAsync(categoriaId)).ReturnsAsync((Categoria?)null);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Teste",
            Valor = 50m,
            Tipo = Transacao.ETipo.Despesa,
            PessoaId = pessoaId,
            CategoriaId = categoriaId,
            Data = DateTime.Today
        };

        await _sut.Invoking(s => s.CreateAsync(dto))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("*Categoria*");
    }

    [Fact]
    public async Task CreateAsync_ComPessoaInexistente_DeveLancarArgumentException()
    {
        var pessoaId = Guid.NewGuid();
        var categoriaId = Guid.NewGuid();

        var categoria = new Categoria { Descricao = "Alimentação", Finalidade = Categoria.EFinalidade.Despesa };
        categoria.Id = categoriaId;

        _categoriaRepoMock.Setup(r => r.GetByIdAsync(categoriaId)).ReturnsAsync(categoria);
        _pessoaRepoMock.Setup(r => r.GetByIdAsync(pessoaId)).ReturnsAsync((Pessoa?)null);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Teste",
            Valor = 50m,
            Tipo = Transacao.ETipo.Despesa,
            PessoaId = pessoaId,
            CategoriaId = categoriaId,
            Data = DateTime.Today
        };

        await _sut.Invoking(s => s.CreateAsync(dto))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("*Pessoa*");
    }

    // ────────────────────────────────────────────────────────────────────────
    // BUG-001: Regras de negócio lançam InvalidOperationException
    // O service propaga a exceção corretamente — o bug está no controller
    // que não captura InvalidOperationException e retorna 500.
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_MenorDeIdadeComReceita_DeveLancarInvalidOperationException()
    {
        // Regra: menor de 18 não pode ter receita
        var pessoaId = Guid.NewGuid();
        var categoriaId = Guid.NewGuid();

        var menor = new Pessoa { Nome = "Jovem", DataNascimento = DateTime.Today.AddYears(-15) };
        menor.Id = pessoaId;

        var categoria = new Categoria { Descricao = "Salário", Finalidade = Categoria.EFinalidade.Receita };
        categoria.Id = categoriaId;

        _pessoaRepoMock.Setup(r => r.GetByIdAsync(pessoaId)).ReturnsAsync(menor);
        _categoriaRepoMock.Setup(r => r.GetByIdAsync(categoriaId)).ReturnsAsync(categoria);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Receita proibida",
            Valor = 500m,
            Tipo = Transacao.ETipo.Receita,
            PessoaId = pessoaId,
            CategoriaId = categoriaId,
            Data = DateTime.Today
        };

        // O service lança InvalidOperationException (correto).
        // BUG-001: O TransacoesController só captura ArgumentException,
        // então a InvalidOperationException vira HTTP 500 no ExceptionMiddleware
        // em vez de HTTP 400 Bad Request.
        await _sut.Invoking(s => s.CreateAsync(dto))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task CreateAsync_CategoriaDespesaComReceita_DeveLancarInvalidOperationException()
    {
        // Regra: categoria de despesa não pode ser usada para receita
        var pessoaId = Guid.NewGuid();
        var categoriaId = Guid.NewGuid();

        var adulto = new Pessoa { Nome = "Adulto", DataNascimento = DateTime.Today.AddYears(-30) };
        adulto.Id = pessoaId;

        var categoriaDespesa = new Categoria { Descricao = "Alimentação", Finalidade = Categoria.EFinalidade.Despesa };
        categoriaDespesa.Id = categoriaId;

        _pessoaRepoMock.Setup(r => r.GetByIdAsync(pessoaId)).ReturnsAsync(adulto);
        _categoriaRepoMock.Setup(r => r.GetByIdAsync(categoriaId)).ReturnsAsync(categoriaDespesa);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Receita com categoria errada",
            Valor = 1000m,
            Tipo = Transacao.ETipo.Receita,
            PessoaId = pessoaId,
            CategoriaId = categoriaId,
            Data = DateTime.Today
        };

        // BUG-001: Mesma situação — controller não captura essa exceção.
        await _sut.Invoking(s => s.CreateAsync(dto))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task CreateAsync_CategoriaReceitaComDespesa_DeveLancarInvalidOperationException()
    {
        var pessoaId = Guid.NewGuid();
        var categoriaId = Guid.NewGuid();

        var adulto = new Pessoa { Nome = "Adulto", DataNascimento = DateTime.Today.AddYears(-30) };
        adulto.Id = pessoaId;

        var categoriaReceita = new Categoria { Descricao = "Salário", Finalidade = Categoria.EFinalidade.Receita };
        categoriaReceita.Id = categoriaId;

        _pessoaRepoMock.Setup(r => r.GetByIdAsync(pessoaId)).ReturnsAsync(adulto);
        _categoriaRepoMock.Setup(r => r.GetByIdAsync(categoriaId)).ReturnsAsync(categoriaReceita);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Despesa com categoria de receita",
            Valor = 200m,
            Tipo = Transacao.ETipo.Despesa,
            PessoaId = pessoaId,
            CategoriaId = categoriaId,
            Data = DateTime.Today
        };

        await _sut.Invoking(s => s.CreateAsync(dto))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    // ────────────────────────────────────────────────────────────────────────
    // BUG-002: Campo Data não é mapeado no retorno de CreateAsync
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_DeveRetornarDataCorretaNoDto()
    {
        // BUG-002: O CreateAsync não mapeia a Data no TransacaoDto retornado.
        // O campo Data sempre retorna DateTime.MinValue (default).
        var pessoaId = Guid.NewGuid();
        var categoriaId = Guid.NewGuid();
        var dataEsperada = new DateTime(2025, 6, 15);

        var pessoa = new Pessoa { Nome = "Paulo", DataNascimento = DateTime.Today.AddYears(-28) };
        pessoa.Id = pessoaId;

        var categoria = new Categoria { Descricao = "Alimentação", Finalidade = Categoria.EFinalidade.Despesa };
        categoria.Id = categoriaId;

        _pessoaRepoMock.Setup(r => r.GetByIdAsync(pessoaId)).ReturnsAsync(pessoa);
        _categoriaRepoMock.Setup(r => r.GetByIdAsync(categoriaId)).ReturnsAsync(categoria);
        _transacaoRepoMock.Setup(r => r.AddAsync(It.IsAny<Transacao>())).Returns(Task.CompletedTask);

        var dto = new CreateTransacaoDto
        {
            Descricao = "Jantar",
            Valor = 60m,
            Tipo = Transacao.ETipo.Despesa,
            PessoaId = pessoaId,
            CategoriaId = categoriaId,
            Data = dataEsperada
        };

        var resultado = await _sut.CreateAsync(dto);

        // Este teste falha devido ao BUG-002 (campo Data não mapeado no retorno)
        resultado.Data.Should().Be(dataEsperada);
    }
}
