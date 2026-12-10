using GastAi.Contracts.Relatorios;

namespace GastAi.Application.Relatorios;

public interface IEvolucaoService
{
    /// <summary>
    /// Receitas, gastos e saldo de cada um dos últimos <paramref name="meses"/> meses, terminando em
    /// <paramref name="ano"/>/<paramref name="mes"/> (do mais antigo para o mais recente). Meses sem
    /// lançamentos aparecem zerados, para o gráfico não "pular" meses.
    /// </summary>
    Task<IReadOnlyList<EvolucaoMensalDto>> GerarAsync(int ano, int mes, int meses = 6, CancellationToken ct = default);
}
