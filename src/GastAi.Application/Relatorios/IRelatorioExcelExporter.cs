using GastAi.Contracts.Lancamentos;
using GastAi.Contracts.Relatorios;

namespace GastAi.Application.Relatorios;

/// <summary>Gera a planilha (.xlsx) do relatório mensal. A implementação fica na Infrastructure, que conhece a biblioteca de planilhas.</summary>
public interface IRelatorioExcelExporter
{
    byte[] Gerar(RelatorioMensalDto relatorio, IReadOnlyList<LancamentoDto> lancamentos);
}
