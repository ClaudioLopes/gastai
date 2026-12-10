namespace GastAi.Contracts.Insights;

/// <summary>Análise em linguagem natural dos gastos de um mês, gerada por IA.</summary>
public record AnaliseFinanceiraDto(string Texto, DateTimeOffset GeradaEm);
