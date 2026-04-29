using FluentAssertions;
using Moq;
using MinhasFinancas.Application.DTOs;
using MinhasFinancas.Application.Services;
using MinhasFinancas.Domain.Entities;
using MinhasFinancas.Domain.Interfaces;
using MinhasFinancas.Domain.ValueObjects;

namespace MinhasFinancas.UnitTests.Application;

/// <summary>
/// Testes unitários para CategoriaService.
/// </summary>
public class CategoriaServiceTests
{
    private readonly Mock<IUnitOfWork> _uowMock;
    private readonly Mock<ICategoriaRepository> _categoriaRepoMock;
    private readonly CategoriaService _sut;

    public CategoriaServiceTests()
    {
        _uowMock = new Mock<IUnitOfWork>();
        _categoriaRepoMock = new Mock<ICategoriaRepository>();
        _uowMock.Setup(u => u.Categorias).Returns(_categoriaRepoMock.Object);
        _uowMock.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);
        _sut = new CategoriaService(_uowMock.Object);
    }

    [Fact]
    public async Task CreateAsync_ComDadosValidos_DeveRetornarCategoriaDto()
    {
        _categoriaRepoMock.Setup(r => r.AddAsync(It.IsAny<Categoria>())).Returns(Task.CompletedTask);

        var dto = new CreateCategoriaDto
        {
            Descricao = "Transporte",
            Finalidade = Categoria.EFinalidade.Despesa
        };

        var resultado = await _sut.CreateAsync(dto);

        resultado.Descricao.Should().Be("Transporte");
        resultado.Finalidade.Should().Be(Categoria.EFinalidade.Despesa);
    }

    [Fact]
    public async Task CreateAsync_ComDtoNulo_DeveLancarArgumentNullException()
    {
        await _sut.Invoking(s => s.CreateAsync(null!))
            .Should().ThrowAsync<ArgumentNullException>();
    }

    [Theory]
    [InlineData(Categoria.EFinalidade.Despesa)]
    [InlineData(Categoria.EFinalidade.Receita)]
    [InlineData(Categoria.EFinalidade.Ambas)]
    public async Task CreateAsync_DeveSalvarTodasAsFinalidades(Categoria.EFinalidade finalidade)
    {
        _categoriaRepoMock.Setup(r => r.AddAsync(It.IsAny<Categoria>())).Returns(Task.CompletedTask);

        var dto = new CreateCategoriaDto { Descricao = "Categoria", Finalidade = finalidade };

        var resultado = await _sut.CreateAsync(dto);

        resultado.Finalidade.Should().Be(finalidade);
        _uowMock.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_ComIdExistente_DeveRetornarCategoriaDto()
    {
        var id = Guid.NewGuid();
        var categoria = new Categoria { Descricao = "Lazer", Finalidade = Categoria.EFinalidade.Despesa };
        categoria.Id = id;

        _categoriaRepoMock.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(categoria);

        var resultado = await _sut.GetByIdAsync(id);

        resultado.Should().NotBeNull();
        resultado!.Descricao.Should().Be("Lazer");
    }

    [Fact]
    public async Task GetByIdAsync_ComIdInexistente_DeveRetornarNull()
    {
        _categoriaRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Categoria?)null);

        var resultado = await _sut.GetByIdAsync(Guid.NewGuid());

        resultado.Should().BeNull();
    }
}
