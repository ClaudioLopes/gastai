using GastAi.Application.Abstractions;
using GastAi.Application.Relatorios;
using GastAi.Domain.Entities;
using GastAi.Domain.Enums;
using Moq;

namespace GastAi.Application.Tests.Relatorios;

public class EvolucaoServiceTests
{
    private readonly Mock<ILancamentoRepository> _lancamentos = new();
    private readonly EvolucaoService _service;

    public EvolucaoServiceTests()
    {
        _service = new EvolucaoService(_lancamentos.Object);
    }

    private static Lancamento Gasto(decimal valor, int ano, int mes)
        => Lancamento.NovoGasto(valor, new DateOnly(ano, mes, 10), "x", 1, FormaPagamento.Pix);

    private static Lancamento Receita(decimal valor, int ano, int mes)
        => Lancamento.NovaReceita(valor, new DateOnly(ano, mes, 5), "x", 7);

    private void DadoLancamentos(params Lancamento[] itens)
        => _lancamentos
            .Setup(r => r.GetByPeriodoAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([.. itens]);

    [Fact]
    public async Task GerarAsync_RetornaUmaLinhaPorMes_DoMaisAntigoAoMaisRecente_InclusiveMesesVazios()
    {
        DadoLancamentos(
            Gasto(100m, 2026, 7), Receita(1000m, 2026, 7),
            Gasto(300m, 2026, 9), Gasto(50m, 2026, 9), Receita(900m, 2026, 9));

        var serie = await _service.GerarAsync(2026, 9, meses: 3);

        Assert.Equal([(2026, 7), (2026, 8), (2026, 9)], serie.Select(s => (s.Ano, s.Mes)));

        Assert.Equal(100m, serie[0].TotalGastos);
        Assert.Equal(1000m, serie[0].TotalReceitas);
        Assert.Equal(900m, serie[0].Saldo);

        Assert.Equal(0m, serie[1].TotalGastos);
        Assert.Equal(0m, serie[1].TotalReceitas);

        Assert.Equal(350m, serie[2].TotalGastos);
        Assert.Equal(550m, serie[2].Saldo);
    }

    [Fact]
    public async Task GerarAsync_AtravessaVirada_DeAno()
    {
        DadoLancamentos();

        var serie = await _service.GerarAsync(2027, 2, meses: 4);

        Assert.Equal([(2026, 11), (2026, 12), (2027, 1), (2027, 2)], serie.Select(s => (s.Ano, s.Mes)));
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1000, 24)]
    public async Task GerarAsync_LimitaAQuantidadeDeMeses(int pedido, int esperado)
    {
        DadoLancamentos();

        var serie = await _service.GerarAsync(2026, 12, pedido);

        Assert.Equal(esperado, serie.Count);
    }

    [Fact]
    public async Task GerarAsync_BuscaOPeriodoCompleto_DoPrimeiroMesAteOFimDoUltimo()
    {
        DadoLancamentos();

        await _service.GerarAsync(2026, 9, meses: 6);

        _lancamentos.Verify(r => r.GetByPeriodoAsync(
            new DateOnly(2026, 4, 1), new DateOnly(2026, 10, 1), It.IsAny<CancellationToken>()), Times.Once);
    }
}
