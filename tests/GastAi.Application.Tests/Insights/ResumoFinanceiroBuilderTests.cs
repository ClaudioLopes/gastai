using GastAi.Application.Insights;
using GastAi.Contracts.Orcamentos;
using GastAi.Contracts.Relatorios;

namespace GastAi.Application.Tests.Insights;

public class ResumoFinanceiroBuilderTests
{
    private static RelatorioMensalDto RelatorioComMercado(bool temMesAnterior = true) => new(
        2026, 9, TotalReceitas: 5000m, TotalGastos: 1200m, Saldo: 3800m,
        GastosPorCategoria:
        [
            new GastoPorCategoriaDto(1, "Alimentação", 800m, 66.7m, 500m, 60m,
            [
                new VariacaoPorDescricaoDto("Restaurante Segredo", 300m, 0m),
                new VariacaoPorDescricaoDto("Mercado", 500m, 500m),
            ]),
        ],
        ComparacaoMesAnterior: new ComparacaoMesAnteriorDto(temMesAnterior, 900m, 33.3m, 5000m, 0m, 4100m));

    private static readonly EvolucaoMensalDto[] Evolucao = [new(2026, 8, 5000m, 900m), new(2026, 9, 5000m, 1200m)];

    [Fact]
    public void Montar_SemDescricoes_NaoVazaNomeDeEstabelecimento()
    {
        var texto = ResumoFinanceiroBuilder.Montar(RelatorioComMercado(), Evolucao, [], incluirDescricoes: false);

        Assert.Contains("Alimentação", texto);
        Assert.Contains("800,00", texto);
        Assert.DoesNotContain("Restaurante Segredo", texto);
        Assert.DoesNotContain("Mercado", texto);
    }

    [Fact]
    public void Montar_ComDescricoes_ListaSoOQueMudou()
    {
        var texto = ResumoFinanceiroBuilder.Montar(RelatorioComMercado(), Evolucao, [], incluirDescricoes: true);

        Assert.Contains("Restaurante Segredo", texto);
        Assert.DoesNotContain("Mercado", texto); // diferença zero: não mudou
    }

    [Fact]
    public void Montar_InformaOrcamentosEEvolucao()
    {
        var orcamentos = new[] { new OrcamentoMensalDto(1, 1, "Alimentação", 2026, 9, 700m, 800m, 114.3m) };

        var texto = ResumoFinanceiroBuilder.Montar(RelatorioComMercado(), Evolucao, orcamentos, incluirDescricoes: false);

        Assert.Contains("limite de", texto);
        Assert.Contains("114,3% consumido", texto);
        Assert.Contains("Evolução dos últimos 2 meses", texto);
    }

    [Fact]
    public void Montar_SemMesAnterior_DizQueNaoHaComparacao()
    {
        var texto = ResumoFinanceiroBuilder.Montar(RelatorioComMercado(temMesAnterior: false), Evolucao, [], incluirDescricoes: true);

        Assert.Contains("Não há dados do mês anterior", texto);
        Assert.DoesNotContain("Restaurante Segredo", texto);
    }
}
