using GastAi.Application.Abstractions;
using GastAi.Application.Orcamentos;
using GastAi.Application.Tests.TestUtils;
using GastAi.Domain.Entities;
using GastAi.Domain.Enums;
using Moq;

namespace GastAi.Application.Tests.Orcamentos;

public class OrcamentoServiceSugestaoTests
{
    private readonly Mock<ILancamentoRepository> _lancamentos = new();
    private readonly OrcamentoService _service;

    private readonly Categoria _alimentacao = new("Alimentação", TipoLancamento.Gasto);
    private readonly Categoria _lazer = new("Lazer", TipoLancamento.Gasto);

    public OrcamentoServiceSugestaoTests()
    {
        EntidadeTestHelpers.DefinirId(_alimentacao, 1);
        EntidadeTestHelpers.DefinirId(_lazer, 4);

        _service = new OrcamentoService(
            Mock.Of<IOrcamentoRepository>(), _lancamentos.Object, Mock.Of<ICategoriaRepository>(), Mock.Of<IUnitOfWork>());
    }

    private static Lancamento Gasto(decimal valor, Categoria categoria, int ano, int mes)
    {
        var lancamento = Lancamento.NovoGasto(valor, new DateOnly(ano, mes, 12), "x", categoria.Id, FormaPagamento.Pix);
        EntidadeTestHelpers.AnexarCategoria(lancamento, categoria);
        return lancamento;
    }

    private void DadoHistorico(params Lancamento[] itens)
        => _lancamentos
            .Setup(r => r.GetByPeriodoAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([.. itens]);

    [Fact]
    public async Task SugerirAsync_UsaMediaDosUltimosTresMesesMaisMargemArredondadaParaCimaEmDezReais()
    {
        // Média de Alimentação: (600 + 700 + 800) / 3 = 700 -> +10% = 770 -> 770.
        // Média de Lazer: (100 + 0 + 105) / 3 -> meses sem gasto de lazer contam como zero: 68,33 -> 75,16 -> 80.
        DadoHistorico(
            Gasto(600m, _alimentacao, 2026, 6), Gasto(100m, _lazer, 2026, 6),
            Gasto(700m, _alimentacao, 2026, 7),
            Gasto(800m, _alimentacao, 2026, 8), Gasto(105m, _lazer, 2026, 8));

        var sugestoes = await _service.SugerirAsync(2026, 9);

        var alimentacao = sugestoes.Single(s => s.CategoriaId == 1);
        Assert.Equal(700m, alimentacao.MediaMensal);
        Assert.Equal(770m, alimentacao.ValorSugerido);
        Assert.Equal(3, alimentacao.MesesConsiderados);

        var lazer = sugestoes.Single(s => s.CategoriaId == 4);
        Assert.Equal(68.33m, lazer.MediaMensal);
        Assert.Equal(80m, lazer.ValorSugerido);
    }

    [Fact]
    public async Task SugerirAsync_TrazOGeralPrimeiro_SomandoTodasAsCategorias_EOrdenaOsDemaisPorMedia()
    {
        DadoHistorico(
            Gasto(300m, _lazer, 2026, 8),
            Gasto(900m, _alimentacao, 2026, 8));

        var sugestoes = await _service.SugerirAsync(2026, 9);

        Assert.Null(sugestoes[0].CategoriaId);
        Assert.Equal("Geral", sugestoes[0].CategoriaNome);
        Assert.Equal(1200m, sugestoes[0].MediaMensal);
        Assert.Equal(1320m, sugestoes[0].ValorSugerido);

        Assert.Equal([1, 4], sugestoes.Skip(1).Select(s => s.CategoriaId!.Value));
    }

    [Fact]
    public async Task SugerirAsync_QuemComecouHaPouco_DivideSoPelosMesesComGasto()
    {
        // Só agosto tem lançamentos: a média não pode ser diluída por 3 meses vazios.
        DadoHistorico(Gasto(500m, _alimentacao, 2026, 8));

        var sugestoes = await _service.SugerirAsync(2026, 9);

        var alimentacao = sugestoes.Single(s => s.CategoriaId == 1);
        Assert.Equal(500m, alimentacao.MediaMensal);
        Assert.Equal(1, alimentacao.MesesConsiderados);
        Assert.Equal(550m, alimentacao.ValorSugerido);
    }

    [Fact]
    public async Task SugerirAsync_SemHistorico_RetornaListaVazia()
    {
        DadoHistorico();

        Assert.Empty(await _service.SugerirAsync(2026, 9));
    }

    [Fact]
    public async Task SugerirAsync_IgnoraReceitas()
    {
        var salario = new Categoria("Salário", TipoLancamento.Receita);
        var receita = Lancamento.NovaReceita(5000m, new DateOnly(2026, 8, 5), "x", 7);
        EntidadeTestHelpers.AnexarCategoria(receita, salario);
        DadoHistorico(receita);

        Assert.Empty(await _service.SugerirAsync(2026, 9));
    }

    [Fact]
    public async Task SugerirAsync_BuscaOsTresMesesAnterioresAoMesPedido_SemIncluiloProprio()
    {
        DadoHistorico();

        await _service.SugerirAsync(2026, 9);

        _lancamentos.Verify(r => r.GetByPeriodoAsync(
            new DateOnly(2026, 6, 1), new DateOnly(2026, 9, 1), It.IsAny<CancellationToken>()), Times.Once);
    }
}
