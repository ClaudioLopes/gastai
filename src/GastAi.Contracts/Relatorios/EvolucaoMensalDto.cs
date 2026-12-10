namespace GastAi.Contracts.Relatorios;

/// <summary>Totais de um mês dentro da série de evolução (receitas, gastos e o saldo resultante).</summary>
public record EvolucaoMensalDto(int Ano, int Mes, decimal TotalReceitas, decimal TotalGastos)
{
    public decimal Saldo => TotalReceitas - TotalGastos;
}
