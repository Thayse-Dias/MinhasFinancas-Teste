using FluentAssertions;
using Moq;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Application.Services;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.Interfaces;

namespace MinhasFinancas.UnitTests.Application;

/// <summary>
/// Testes unitários para PessoaService.
///
/// Documenta bugs encontrados:
///   BUG-003: DeleteAsync no RepositoryBase não lança KeyNotFoundException
///            quando a entidade não existe, então o controller sempre retorna
///            HTTP 204 mesmo para IDs inexistentes (deveria retornar 404).
/// </summary>
public class PessoaServiceTests
{
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly Mock<IPessoaRepository> _pessoaRepoMock;
    private readonly PessoaService _sut;

    public PessoaServiceTests()
    {
        _uowMock = new Mock<IUnitOfWork>();
        _pessoaRepoMock = new Mock<IPessoaRepository>();
        _uowMock.Setup(u => u.Pessoas).Returns(_pessoaRepoMock.Object);
        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);
        _sut = new PessoaService(_uowMock.Object);
    }

    // ────────────────────────────────────────────────────────────────────────
    // CreateAsync
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ComDadosValidos_DeveRetornarPessoaDto()
    {
        _pessoaRepoMock.Setup(r => r.AddAsync(It.IsAny<Pessoa>())).Returns(Task.CompletedTask);

        var dto = new CreatePessoaDto
        {
            Nome = "Lúcia",
            DataNascimento = new DateTime(1990, 5, 20)
        };

        var resultado = await _sut.CreateAsync(dto);

        resultado.Nome.Should().Be("Lúcia");
        resultado.DataNascimento.Should().Be(new DateTime(1990, 5, 20));
    }

    [Fact]
    public async Task CreateAsync_DeveCalcularIdadeNoRetorno()
    {
        _pessoaRepoMock.Setup(r => r.AddAsync(It.IsAny<Pessoa>())).Returns(Task.CompletedTask);

        var dataDeNascimento = DateTime.Today.AddYears(-30);
        var dto = new CreatePessoaDto { Nome = "Marcos", DataNascimento = dataDeNascimento };

        var resultado = await _sut.CreateAsync(dto);

        resultado.Idade.Should().Be(30);
    }

    [Fact]
    public async Task CreateAsync_ComDtoNulo_DeveLancarArgumentNullException()
    {
        await _sut.Invoking(s => s.CreateAsync(null!))
            .Should().ThrowAsync<ArgumentNullException>();
    }

    // ────────────────────────────────────────────────────────────────────────
    // GetByIdAsync
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_ComIdExistente_DeveRetornarPessoaDto()
    {
        var id = Guid.NewGuid();
        var pessoa = new Pessoa { Nome = "Rodrigo", DataNascimento = new DateTime(1985, 3, 10) };
        pessoa.Id = id;

        _pessoaRepoMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(pessoa);

        var resultado = await _sut.GetByIdAsync(id);

        resultado.Should().NotBeNull();
        resultado!.Id.Should().Be(id);
        resultado.Nome.Should().Be("Rodrigo");
    }

    [Fact]
    public async Task GetByIdAsync_ComIdInexistente_DeveRetornarNull()
    {
        _pessoaRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Pessoa?)null);

        var resultado = await _sut.GetByIdAsync(Guid.NewGuid());

        resultado.Should().BeNull();
    }

    // ────────────────────────────────────────────────────────────────────────
    // UpdateAsync
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ComPessoaExistente_DeveAtualizarDados()
    {
        var id = Guid.NewGuid();
        var pessoa = new Pessoa { Nome = "Nome Antigo", DataNascimento = new DateTime(1980, 1, 1) };
        pessoa.Id = id;

        _pessoaRepoMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(pessoa);
        _pessoaRepoMock.Setup(r => r.UpdateAsync(It.IsAny<Pessoa>())).Returns(Task.CompletedTask);

        var dto = new UpdatePessoaDto { Nome = "Nome Novo", DataNascimento = new DateTime(1980, 1, 1) };

        await _sut.UpdateAsync(id, dto);

        pessoa.Nome.Should().Be("Nome Novo");
        _uowMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ComPessoaInexistente_DeveLancarKeyNotFoundException()
    {
        _pessoaRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Pessoa?)null);

        var dto = new UpdatePessoaDto { Nome = "Teste", DataNascimento = DateTime.Today.AddYears(-20) };

        await _sut.Invoking(s => s.UpdateAsync(Guid.NewGuid(), dto))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    // ────────────────────────────────────────────────────────────────────────
    // BUG-003: DeleteAsync — sem KeyNotFoundException para ID inexistente
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_ComIdInexistente_NaoDeveLancarExcecao_DocumentaBug003()
    {
        // BUG-003: RepositoryBase.DeleteAsync(Guid) faz GetByIdAsync e, se
        // entity == null, silenciosamente não faz nada. O PessoasController
        // captura KeyNotFoundException para retornar 404, mas como a exceção
        // nunca é lançada, DELETE para ID inexistente sempre retorna 204.
        _pessoaRepoMock
            .Setup(r => r.DeleteAsync(It.IsAny<Guid>()))
            .Returns(Task.CompletedTask); // simula o comportamento atual: noop

        // Não deve lançar exceção — o service apenas delega
        await _sut.Invoking(s => s.DeleteAsync(Guid.NewGuid()))
            .Should().NotThrowAsync();

        // A intenção seria que retornasse 404. Documentado como BUG-003.
    }

    [Fact]
    public async Task DeleteAsync_ComIdExistente_DeveChamarRepositorioESalvar()
    {
        var id = Guid.NewGuid();
        _pessoaRepoMock.Setup(r => r.DeleteAsync(id)).Returns(Task.CompletedTask);

        await _sut.DeleteAsync(id);

        _pessoaRepoMock.Verify(r => r.DeleteAsync(id), Times.Once);
        _uowMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }
}
