using GastAi.Application.Abstractions;
using GastAi.Contracts.Relatorios;
using GastAi.Domain.Enums;

namespace GastAi.Application.Relatorios;

public class EvolucaoService(ILancamentoRepository lancamentos) : IEvolucaoService
{
    private const int MinMeses = 2;
    private const int MaxMeses = 24;

    public async Task<IReadOnlyList<EvolucaoMensalDto>> GerarAsync(
        int ano, int mes, int meses = 6, CancellationToken ct = default)
    {
        meses = Math.Clamp(meses, MinMeses, MaxMeses);

        var mesFinal = new DateOnly(ano, mes, 1);
        var primeiroMes = mesFinal.AddMonths(-(meses - 1));

        var doPeriodo = await lancamentos.GetByPeriodoAsync(primeiroMes, mesFinal.AddMonths(1), ct);

        var totaisPorMes = doPeriodo
            .GroupBy(l => new DateOnly(l.Data.Year, l.Data.Month, 1))
            .ToDictionary(
                g => g.Key,
                g => (
                    Receitas: g.Where(l => l.Tipo == TipoLancamento.Receita).Sum(l => l.Valor),
                    Gastos: g.Where(l => l.Tipo == TipoLancamento.Gasto).Sum(l => l.Valor)));

        return Enumerable.Range(0, meses)
            .Select(i => primeiroMes.AddMonths(i))
            .Select(m =>
            {
                var (receitas, gastos) = totaisPorMes.GetValueOrDefault(m);
                return new EvolucaoMensalDto(m.Year, m.Month, receitas, gastos);
            })
            .ToList();
    }
}
