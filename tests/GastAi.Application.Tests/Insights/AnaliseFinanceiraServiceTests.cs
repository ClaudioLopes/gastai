using GastAi.Application.Insights;
using GastAi.Application.Orcamentos;
using GastAi.Application.Relatorios;
using GastAi.Contracts.Orcamentos;
using GastAi.Contracts.Relatorios;
using GastAi.Domain.Exceptions;
using Moq;

namespace GastAi.Application.Tests.Insights;

public class AnaliseFinanceiraServiceTests
{
    private sealed class RelogioFalso(DateTimeOffset agora) : TimeProvider
    {
        public DateTimeOffset Agora { get; set; } = agora;
        public override DateTimeOffset GetUtcNow() => Agora;
    }

    private readonly Mock<IRelatorioMensalService> _relatorios = new();
    private readonly Mock<IEvolucaoService> _evolucoes = new();
    private readonly Mock<IOrcamentoService> _orcamentos = new();
    private readonly Mock<IGeradorDeTexto> _gerador = new();
    private readonly RelogioFalso _relogio = new(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));
    private readonly CacheDeAnalises _cache = new();

    private AnaliseFinanceiraService CriarServico(bool incluirDescricoes = false)
        => new(_relatorios.Object, _evolucoes.Object, _orcamentos.Object, _gerador.Object, _cache,
            new AnaliseFinanceiraOptions { IncluirDescricoes = incluirDescricoes }, _relogio);

    private void DadoRelatorio(decimal gastos, decimal receitas = 0m)
    {
        _relatorios.Setup(r => r.GerarAsync(2026, 9, It.IsAny<CancellationToken>())).ReturnsAsync(new RelatorioMensalDto(
            2026, 9, receitas, gastos, receitas - gastos, [],
            new ComparacaoMesAnteriorDto(false, 0m, null, 0m, null, 0m)));
        _evolucoes.Setup(e => e.GerarAsync(2026, 9, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new EvolucaoMensalDto(2026, 9, receitas, gastos)]);
        _orcamentos.Setup(o => o.ListarAsync(2026, 9, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _gerador.Setup(g => g.GerarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("  - Você gastou R$ 100,00.  ");
    }

    [Fact]
    public async Task GerarAsync_EnviaResumoEInstrucaoParaAIA_EDevolveTextoLimpo()
    {
        DadoRelatorio(gastos: 100m, receitas: 1000m);

        var analise = await CriarServico().GerarAsync(2026, 9);

        Assert.Equal("- Você gastou R$ 100,00.", analise.Texto);
        Assert.Equal(_relogio.Agora, analise.GeradaEm);
        _gerador.Verify(g => g.GerarAsync(
            AnaliseFinanceiraService.InstrucaoDeSistema,
            It.Is<string>(c => c.Contains("setembro de 2026") && c.Contains("Gastos:")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GerarAsync_MesmosNumeros_ReaproveitaCacheSemChamarAIADeNovo()
    {
        DadoRelatorio(gastos: 100m);
        var servico = CriarServico();

        await servico.GerarAsync(2026, 9);
        _relogio.Agora += TimeSpan.FromMinutes(10);
        await servico.GerarAsync(2026, 9);

        _gerador.Verify(g => g.GerarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GerarAsync_CacheVencido_ChamaAIADeNovo()
    {
        DadoRelatorio(gastos: 100m);
        var servico = CriarServico();

        await servico.GerarAsync(2026, 9);
        _relogio.Agora += TimeSpan.FromMinutes(31);
        await servico.GerarAsync(2026, 9);

        _gerador.Verify(g => g.GerarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GerarAsync_NumerosMudaram_NaoUsaCacheAntigo()
    {
        var servico = CriarServico();
        DadoRelatorio(gastos: 100m);
        await servico.GerarAsync(2026, 9);

        DadoRelatorio(gastos: 250m);
        await servico.GerarAsync(2026, 9);

        _gerador.Verify(g => g.GerarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GerarAsync_MesSemLancamentos_RecusaSemGastarCotaDaIA()
    {
        DadoRelatorio(gastos: 0m, receitas: 0m);

        await Assert.ThrowsAsync<DomainException>(() => CriarServico().GerarAsync(2026, 9));

        _gerador.Verify(g => g.GerarAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(2026, 0)]
    [InlineData(2026, 13)]
    [InlineData(1900, 5)]
    public async Task GerarAsync_PeriodoInvalido_LancaDomainException(int ano, int mes)
    {
        await Assert.ThrowsAsync<DomainException>(() => CriarServico().GerarAsync(ano, mes));
    }
}
