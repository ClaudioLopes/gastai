using GastAi.Contracts.Insights;

namespace GastAi.Application.Insights;

public interface IAnaliseFinanceiraService
{
    /// <summary>Gera (ou reaproveita, se os números não mudaram) a análise em linguagem natural do mês.</summary>
    /// <exception cref="Domain.Exceptions.DomainException">O mês não tem lançamentos para analisar.</exception>
    /// <exception cref="Exceptions.AnaliseIndisponivelException">A IA não está configurada ou não respondeu.</exception>
    Task<AnaliseFinanceiraDto> GerarAsync(int ano, int mes, CancellationToken ct = default);
}
